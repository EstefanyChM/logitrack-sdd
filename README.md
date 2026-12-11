# LogiTrack

## Tokens de desarrollo

Los JWT de `dotnet user-jwts` son solo para verificación manual en desarrollo local. La herramienta guarda su clave de firma en User Secrets. No publiques los tokens ni commits las claves o la configuración local generada; las pruebas automáticas crean sus propios JWT.

Desde la raíz del repositorio, crea tokens con expiración de un día:

```powershell
dotnet user-jwts create --project .\back\src\LogiTrack.Api\LogiTrack.Api.csproj --name operador-local --role Operator --audience http://localhost:5239 --valid-for 1d
dotnet user-jwts create --project .\back\src\LogiTrack.Api\LogiTrack.Api.csproj --name conductor-activo --role Driver --claim "driverId=fa85f645-7174-4562-b3fc-2c963f66afa6" --audience http://localhost:5239 --valid-for 1d
dotnet user-jwts create --project .\back\src\LogiTrack.Api\LogiTrack.Api.csproj --name conductor-inactivo --role Driver --claim "driverId=b22c6d89-4d17-48be-a438-5f3c6a1e07a1" --audience http://localhost:5239 --valid-for 1d
```

Cada comando muestra un identificador y el token. Para volver a imprimirlo, lista los tokens y usa el identificador correspondiente:

```powershell
dotnet user-jwts list --project .\back\src\LogiTrack.Api\LogiTrack.Api.csproj
dotnet user-jwts print <id> --project .\back\src\LogiTrack.Api\LogiTrack.Api.csproj --output token
```

La herramienta puede actualizar `appsettings.Development.json` con emisor y audiencia. Mantén esos valores como configuración local y no los incluyas en commits; la clave de firma se almacena en User Secrets.
