using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using LogiTrack.Data.Entities;
using LogiTrack.Services;

namespace LogiTrack.Api.Tests.Http;

public sealed class OrdersHttpTests(PostgreSqlFixture fixture)
    : IClassFixture<PostgreSqlFixture>
{
    private const string OrdersEndpoint = "/api/v1/orders";

    [Fact]
    public async Task OperatorCreatesOrderWithLocationAndPersistedPendingResponse()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.PostAsJsonAsync(OrdersEndpoint, new
        {
            customerName = "  Ana Pérez  ",
            deliveryAddress = "  Av. Central 123  ",
            totalAmount = 150.50m
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.False(response.Headers.Location.IsAbsoluteUri);
        using var body = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        var orderId = body.RootElement.GetProperty("id").GetGuid();
        Assert.Equal($"/api/v1/orders/{orderId}", response.Headers.Location.OriginalString);
        Assert.Equal("Pending", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, body.RootElement.GetProperty("driverId").ValueKind);
        Assert.Equal("Ana Pérez", body.RootElement.GetProperty("customerName").GetString());
        Assert.Equal(
            "Av. Central 123",
            body.RootElement.GetProperty("deliveryAddress").GetString());
        Assert.Equal(
            TimeSpan.Zero,
            body.RootElement.GetProperty("createdAt").GetDateTimeOffset().Offset);

        await using var dbContext = fixture.CreateDbContext();
        var persistedOrder = await dbContext.Orders.FindAsync(orderId);
        Assert.NotNull(persistedOrder);
        Assert.Equal("Pending", persistedOrder.Status.ToString());
        Assert.Null(persistedOrder.DriverId);
        Assert.Equal(150.50m, persistedOrder.TotalAmount);
    }

    [Fact]
    public async Task InvalidOrderCreationReturnsValidationProblemWithFieldErrors()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.PostAsJsonAsync(OrdersEndpoint, new
        {
            customerName = "Ana",
            deliveryAddress = "Av. Central 123",
            totalAmount = 0m
        });

        using var problem = await AssertValidationProblemAsync(response);
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(
            "totalAmount",
            out _));
    }

    [Fact]
    public async Task DriverCannotCreateOrder()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Driver, Guid.NewGuid());

        using var response = await client.PostAsJsonAsync(OrdersEndpoint, new
        {
            customerName = "Ana",
            deliveryAddress = "Av. Central 123",
            totalAmount = 10m
        });

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "auth.forbidden");
    }

    [Fact]
    public async Task CreatingOrderWithoutTokenReturnsUnauthorizedProblem()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(OrdersEndpoint, new
        {
            customerName = "Ana",
            deliveryAddress = "Av. Central 123",
            totalAmount = 10m
        });

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "auth.unauthorized");
    }

    [Fact]
    public async Task OperatorAssignsActiveDriverToPendingOrderAndPersistsAssignment()
    {
        await fixture.ClearDataAsync();
        var driver = Driver.Create("Conductor activo", true);
        var order = CreateOrder("Pedido pendiente");
        await PersistAsync([driver], [order]);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.PutAsJsonAsync(
            $"{OrdersEndpoint}/{order.Id}/assign",
            new { driverId = driver.Id });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        Assert.Equal(order.Id, body.RootElement.GetProperty("id").GetGuid());
        Assert.Equal("Assigned", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(driver.Id, body.RootElement.GetProperty("driverId").GetGuid());

        await using var dbContext = fixture.CreateDbContext();
        var persistedOrder = await dbContext.Orders.FindAsync(order.Id);
        Assert.NotNull(persistedOrder);
        Assert.Equal(OrderStatus.Assigned, persistedOrder.Status);
        Assert.Equal(driver.Id, persistedOrder.DriverId);
    }

    [Fact]
    public async Task OperatorReassignsActiveDriverToAssignedOrder()
    {
        await fixture.ClearDataAsync();
        var previousDriver = Driver.Create("Conductor anterior", true);
        var newDriver = Driver.Create("Conductor nuevo", true);
        var order = CreateOrder("Pedido asignado", previousDriver);
        await PersistAsync([previousDriver, newDriver], [order]);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.PutAsJsonAsync(
            $"{OrdersEndpoint}/{order.Id}/assign",
            new { driverId = newDriver.Id });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        Assert.Equal("Assigned", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(newDriver.Id, body.RootElement.GetProperty("driverId").GetGuid());

        await using var dbContext = fixture.CreateDbContext();
        var persistedOrder = await dbContext.Orders.FindAsync(order.Id);
        Assert.NotNull(persistedOrder);
        Assert.Equal(newDriver.Id, persistedOrder.DriverId);
    }

    [Fact]
    public async Task AssigningMissingOrderReturnsNotFoundProblem()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.PutAsJsonAsync(
            $"{OrdersEndpoint}/{Guid.NewGuid()}/assign",
            new { driverId = Guid.NewGuid() });

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "order.not_found");
    }

    [Fact]
    public async Task AssigningMissingDriverReturnsNotFoundProblem()
    {
        await fixture.ClearDataAsync();
        var order = CreateOrder("Pedido pendiente");
        await PersistAsync([], [order]);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.PutAsJsonAsync(
            $"{OrdersEndpoint}/{order.Id}/assign",
            new { driverId = Guid.NewGuid() });

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "driver.not_found");
    }

    [Fact]
    public async Task AssigningInactiveDriverReturnsConflictProblem()
    {
        await fixture.ClearDataAsync();
        var inactiveDriver = Driver.Create("Conductor inactivo", false);
        var order = CreateOrder("Pedido pendiente");
        await PersistAsync([inactiveDriver], [order]);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.PutAsJsonAsync(
            $"{OrdersEndpoint}/{order.Id}/assign",
            new { driverId = inactiveDriver.Id });

        await AssertProblemAsync(response, HttpStatusCode.Conflict, "driver.inactive");
    }

    [Theory]
    [InlineData(OrderStatus.InTransit)]
    [InlineData(OrderStatus.Delivered)]
    public async Task AssigningOrderInNonAssignableStateReturnsConflictProblem(
        OrderStatus status)
    {
        await fixture.ClearDataAsync();
        var currentDriver = Driver.Create("Conductor actual", true);
        var targetDriver = Driver.Create("Conductor destino", true);
        var order = CreateOrder("Pedido no asignable", currentDriver);
        Assert.True(order.StartDelivery().IsSuccess);
        if (status == OrderStatus.Delivered)
        {
            Assert.True(order.MarkAsDelivered().IsSuccess);
        }

        await PersistAsync([currentDriver, targetDriver], [order]);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.PutAsJsonAsync(
            $"{OrdersEndpoint}/{order.Id}/assign",
            new { driverId = targetDriver.Id });

        await AssertProblemAsync(
            response,
            HttpStatusCode.Conflict,
            "order.assign_not_allowed");
    }

    [Fact]
    public async Task AssigningWithMalformedDriverIdReturnsValidationProblem()
    {
        await fixture.ClearDataAsync();
        var order = CreateOrder("Pedido pendiente");
        await PersistAsync([], [order]);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);
        using var content = new StringContent(
            "{\"driverId\":\"not-a-guid\"}",
            Encoding.UTF8,
            "application/json");

        using var response = await client.PutAsync(
            $"{OrdersEndpoint}/{order.Id}/assign",
            content);

        using var problem = await AssertValidationProblemAsync(response);
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(
            "driverId",
            out _));
    }

    [Fact]
    public async Task DriverCannotAssignOrder()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Driver, Guid.NewGuid());

        using var response = await client.PutAsJsonAsync(
            $"{OrdersEndpoint}/{Guid.NewGuid()}/assign",
            new { driverId = Guid.NewGuid() });

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "auth.forbidden");
    }

    [Fact]
    public async Task AssigningWithoutTokenReturnsUnauthorizedProblem()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.PutAsJsonAsync(
            $"{OrdersEndpoint}/{Guid.NewGuid()}/assign",
            new { driverId = Guid.NewGuid() });

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "auth.unauthorized");
    }

    [Fact]
    public async Task DriverAdvancesAssignedOrderToInTransitAndPersistsStatus()
    {
        await fixture.ClearDataAsync();
        var driver = Driver.Create("Conductor", true);
        var order = CreateOrder("Pedido asignado", driver);
        await PersistAsync([driver], [order]);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Driver, driver.Id);

        using var response = await client.PatchAsJsonAsync(
            $"{OrdersEndpoint}/{order.Id}/status",
            new { newStatus = "InTransit" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        Assert.Equal(order.Id, body.RootElement.GetProperty("id").GetGuid());
        Assert.Equal("InTransit", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(driver.Id, body.RootElement.GetProperty("driverId").GetGuid());

        await using var dbContext = fixture.CreateDbContext();
        var persistedOrder = await dbContext.Orders.FindAsync(order.Id);
        Assert.NotNull(persistedOrder);
        Assert.Equal(OrderStatus.InTransit, persistedOrder.Status);
    }

    [Fact]
    public async Task DriverAdvancesInTransitOrderToDeliveredAndPersistsStatus()
    {
        await fixture.ClearDataAsync();
        var driver = Driver.Create("Conductor", true);
        var order = CreateOrder("Pedido en tránsito", driver);
        Assert.True(order.StartDelivery().IsSuccess);
        await PersistAsync([driver], [order]);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Driver, driver.Id);

        using var response = await client.PatchAsJsonAsync(
            $"{OrdersEndpoint}/{order.Id}/status",
            new { newStatus = "Delivered" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        Assert.Equal(order.Id, body.RootElement.GetProperty("id").GetGuid());
        Assert.Equal("Delivered", body.RootElement.GetProperty("status").GetString());
        Assert.Equal(driver.Id, body.RootElement.GetProperty("driverId").GetGuid());

        await using var dbContext = fixture.CreateDbContext();
        var persistedOrder = await dbContext.Orders.FindAsync(order.Id);
        Assert.NotNull(persistedOrder);
        Assert.Equal(OrderStatus.Delivered, persistedOrder.Status);
    }

    [Fact]
    public async Task DriverCannotAdvancePendingOrder()
    {
        await fixture.ClearDataAsync();
        var order = CreateOrder("Pedido pendiente");
        await PersistAsync([], [order]);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Driver, Guid.NewGuid());

        using var response = await client.PatchAsJsonAsync(
            $"{OrdersEndpoint}/{order.Id}/status",
            new { newStatus = "InTransit" });

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "order.not_found");
    }

    [Fact]
    public async Task DriverCannotAdvanceDeliveredOrderToAnotherState()
    {
        await fixture.ClearDataAsync();
        var driver = Driver.Create("Conductor", true);
        var order = CreateOrder("Pedido entregado", driver);
        Assert.True(order.StartDelivery().IsSuccess);
        Assert.True(order.MarkAsDelivered().IsSuccess);
        await PersistAsync([driver], [order]);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Driver, driver.Id);

        using var response = await client.PatchAsJsonAsync(
            $"{OrdersEndpoint}/{order.Id}/status",
            new { newStatus = "InTransit" });

        await AssertProblemAsync(
            response,
            HttpStatusCode.Conflict,
            "order.invalid_transition");
    }

    [Theory]
    [InlineData("{\"newStatus\":\"foo\"}", "newStatus")]
    [InlineData("{\"newStatus\":7}", "newStatus")]
    [InlineData("{\"newStatus\":\"Pending,Assigned\"}", "newStatus")]
    [InlineData("{}", "newStatus")]
    public async Task InvalidStatusRequestReturnsValidationProblem(
        string json,
        string errorField)
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Driver, Guid.NewGuid());
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await client.PatchAsync(
            $"{OrdersEndpoint}/{Guid.NewGuid()}/status",
            content);

        using var problem = await AssertValidationProblemAsync(response);
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(
            errorField,
            out _));
    }

    [Fact]
    public async Task InvalidOrderIdReturnsValidationProblem()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Driver, Guid.NewGuid());

        using var response = await client.PatchAsJsonAsync(
            $"{OrdersEndpoint}/not-a-guid/status",
            new { newStatus = "InTransit" });

        using var problem = await AssertValidationProblemAsync(response);
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty("id", out _));
    }

    [Fact]
    public async Task OperatorCannotChangeOrderStatus()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.PatchAsJsonAsync(
            $"{OrdersEndpoint}/{Guid.NewGuid()}/status",
            new { newStatus = "InTransit" });

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "auth.forbidden");
    }

    [Fact]
    public async Task ChangingOrderStatusWithoutTokenReturnsUnauthorizedProblem()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.PatchAsJsonAsync(
            $"{OrdersEndpoint}/{Guid.NewGuid()}/status",
            new { newStatus = "InTransit" });

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "auth.unauthorized");
    }

    [Fact]
    public async Task DriverCannotChangeAnotherDriversOrderAndOrderRemainsUnchanged()
    {
        await fixture.ClearDataAsync();
        var owner = Driver.Create("Conductor propietario", true);
        var otherDriver = Driver.Create("Otro conductor", true);
        var order = CreateOrder("Pedido asignado", owner);
        await PersistAsync([owner, otherDriver], [order]);
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Driver, otherDriver.Id);

        using var response = await client.PatchAsJsonAsync(
            $"{OrdersEndpoint}/{order.Id}/status",
            new { newStatus = "InTransit" });

        await AssertProblemAsync(response, HttpStatusCode.NotFound, "order.not_found");

        await using var dbContext = fixture.CreateDbContext();
        var persistedOrder = await dbContext.Orders.FindAsync(order.Id);
        Assert.NotNull(persistedOrder);
        Assert.Equal(OrderStatus.Assigned, persistedOrder.Status);
        Assert.Equal(owner.Id, persistedOrder.DriverId);
    }

    [Fact]
    public async Task OperatorCanFilterOrdersByStatus()
    {
        await fixture.ClearDataAsync();
        var driver = Driver.Create("Conductor", true);
        var pendingOrder = CreateOrder("Pendiente");
        var assignedOrder = CreateOrder("Asignado", driver);
        await PersistAsync([driver], [pendingOrder, assignedOrder]);

        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.GetAsync($"{OrdersEndpoint}?status=Assigned");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        var orders = body.RootElement.EnumerateArray().ToArray();
        var order = Assert.Single(orders);
        Assert.Equal(assignedOrder.Id, order.GetProperty("id").GetGuid());
        Assert.Equal("Assigned", order.GetProperty("status").GetString());
        Assert.NotEqual(pendingOrder.Id, order.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task OperatorCanFilterOrdersByDriverId()
    {
        await fixture.ClearDataAsync();
        var requestedDriver = Driver.Create("Conductor solicitado", true);
        var otherDriver = Driver.Create("Otro conductor", true);
        var requestedOrder = CreateOrder("Pedido solicitado", requestedDriver);
        var otherOrder = CreateOrder("Otro pedido", otherDriver);
        await PersistAsync(
            [requestedDriver, otherDriver],
            [requestedOrder, otherOrder]);

        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.GetAsync(
            $"{OrdersEndpoint}?driverId={requestedDriver.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        var order = Assert.Single(body.RootElement.EnumerateArray());
        Assert.Equal(requestedOrder.Id, order.GetProperty("id").GetGuid());
        Assert.NotEqual(otherOrder.Id, order.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task DriverWithoutFilterOnlySeesTheirOrders()
    {
        await fixture.ClearDataAsync();
        var driver = Driver.Create("Conductor autenticado", true);
        var otherDriver = Driver.Create("Otro conductor", true);
        var ownOrder = CreateOrder("Pedido propio", driver);
        var otherOrder = CreateOrder("Pedido ajeno", otherDriver);
        await PersistAsync([driver, otherDriver], [ownOrder, otherOrder]);

        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Driver, driver.Id);

        using var response = await client.GetAsync(OrdersEndpoint);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        var order = Assert.Single(body.RootElement.EnumerateArray());
        Assert.Equal(ownOrder.Id, order.GetProperty("id").GetGuid());
        Assert.NotEqual(otherOrder.Id, order.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task ListingOrdersWithoutTokenReturnsUnauthorizedProblem()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(OrdersEndpoint);

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "auth.unauthorized");
    }

    [Theory]
    [InlineData("?status=foo", "status")]
    [InlineData("?driverId=abc", "driverId")]
    public async Task InvalidFiltersReturnValidationProblemWithFieldErrors(
        string query,
        string field)
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Operator);

        using var response = await client.GetAsync($"{OrdersEndpoint}{query}");

        using var problem = await AssertValidationProblemAsync(response);
        Assert.True(problem.RootElement.GetProperty("errors").TryGetProperty(field, out _));
    }

    [Fact]
    public async Task DriverCannotFilterByAnotherDriversId()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Driver, Guid.NewGuid());

        using var response = await client.GetAsync(
            $"{OrdersEndpoint}?driverId={Guid.NewGuid()}");

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "auth.forbidden");
    }

    [Fact]
    public async Task DriverWithoutDriverIdClaimCannotListOrders()
    {
        await fixture.ClearDataAsync();
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        Authenticate(client, UserRoles.Driver);

        using var response = await client.GetAsync(OrdersEndpoint);

        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "auth.forbidden");
    }

    private ApiWebApplicationFactory CreateFactory()
    {
        return new ApiWebApplicationFactory("Testing", fixture.ConnectionString);
    }

    private static void Authenticate(HttpClient client, string role, Guid? driverId = null)
    {
        var token = TestJwtTokenFactory.Create(role, driverId);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            token);
    }

    private static Order CreateOrder(string customerName, Driver? driver = null)
    {
        var creationResult = Order.Create(
            customerName,
            "Dirección de entrega",
            125.50m,
            DateTimeOffset.UtcNow);
        Assert.True(creationResult.IsSuccess);
        var order = creationResult.Value;
        if (driver is not null)
        {
            Assert.True(order.AssignDriver(driver).IsSuccess);
        }

        return order;
    }

    private async Task PersistAsync(
        IReadOnlyCollection<Driver> drivers,
        IReadOnlyCollection<Order> orders)
    {
        await using var dbContext = fixture.CreateDbContext();
        dbContext.Drivers.AddRange(drivers);
        dbContext.Orders.AddRange(orders);
        await dbContext.SaveChangesAsync();
    }

    private static async Task<JsonDocument> AssertValidationProblemAsync(
        HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        var problem = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        Assert.Equal(
            "validation.failed",
            problem.RootElement.GetProperty("code").GetString());
        return problem;
    }

    private static async Task AssertProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode statusCode,
        string code)
    {
        Assert.Equal(statusCode, response.StatusCode);
        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);
        using var problem = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync());
        Assert.Equal(code, problem.RootElement.GetProperty("code").GetString());
    }
}
