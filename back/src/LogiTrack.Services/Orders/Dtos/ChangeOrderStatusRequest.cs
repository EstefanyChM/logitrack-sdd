using System.ComponentModel.DataAnnotations;
using LogiTrack.Data.Entities;

namespace LogiTrack.Services.Orders.Dtos;

public sealed record ChangeOrderStatusRequest([param: Required] OrderStatus? NewStatus);
