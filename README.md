# QA/QC Forms

App web en C# (ASP.NET Core Razor Pages, .NET 11, SQLite) para llenar digitalmente los formularios de campo:

| Formulario | Documento |
|---|---|
| Torque Report | Form-QAQC-04 Rev. 2.0 |
| Insulation Resistance (Megger) | Form-QAQC-03 Rev. 1.0 |
| Continuity / Point to Point | Form-QAQC-02 Rev. 1.0 |

## Ejecutar
```
dotnet run --urls http://localhost:5005
```

## Datos de prueba (estáticos)
`Data/seed.json` contiene usuarios y formularios **ficticios**. Se cargan al crear la BD vacía.
En `Development`, `SeedData:ResetOnStart=true` recrea `qaqc.db` desde ese JSON en cada arranque,
así los datos siempre quedan igual. Para dejar de recrearla, ponlo en `false`.

| Usuario | Contraseña | Rol / formularios |
|---|---|---|
| admin | Admin-Demo-2026! | Administrador (todo) |
| tecnico1 | Demo-1234! | Torque |
| tecnico2 | Demo-1234! | Megger, Point to Point |
| inactivo | Demo-1234! | Desactivado (no puede ingresar) |

> Solo para pruebas. En producción pon `SeedData:Enabled=false` y crea el administrador con `SeedAdmin__Password`.

## Coordenadas
El navegador captura GPS al abrir el formulario y al guardar/enviar. **Enviar** exige coordenadas.
La geolocalización solo funciona en HTTPS o `localhost`.