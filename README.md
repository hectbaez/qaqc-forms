# QA/QC Forms

App web en C# (ASP.NET Core Razor Pages, .NET 11) para llenar digitalmente los formularios de campo:

| Formulario | Documento |
|---|---|
| Torque Report | Form-QAQC-04 Rev. 2.0 |
| Insulation Resistance (Megger) | Form-QAQC-03 Rev. 1.0 |
| Continuity / Point to Point | Form-QAQC-02 Rev. 1.0 |

## Ejecutar
```
dotnet run --urls http://localhost:5005
```

## "Base de datos" en archivos JSON (solo para pruebas)
No hay base de datos real. Todo se guarda en archivos JSON dentro de `Data/db/`:

- `users.json` – usuarios, roles y formularios que puede llenar cada uno.
- `submissions.json` – formularios llenados (cabecera, coordenadas y el contenido en el objeto `data`).

Puedes editarlos a mano con la app detenida. Cada cambio hecho en la app (crear usuario, guardar o enviar un
formulario) reescribe estos archivos. Para volver a los datos originales: `git checkout Data/db`.
La carpeta se cambia con `JsonDb:Path` en `appsettings*.json`.

En `users.json` puedes poner `"password": "texto"` (texto plano, **solo pruebas**); se convierte a hash al cargar.
Los usuarios creados desde la app guardan solo `passwordHash`.

| Usuario | Contraseña | Rol / formularios |
|---|---|---|
| admin | Admin-Demo-2026! | Administrador (todo) |
| tecnico1 | Demo-1234! | Torque |
| tecnico2 | Demo-1234! | Megger, Point to Point |
| inactivo | Demo-1234! | Desactivado (no puede ingresar) |

> Los datos son ficticios. Este almacenamiento no es seguro ni apto para producción
> (un solo proceso, sin transacciones, contraseñas de ejemplo públicas).

## Coordenadas
El navegador captura GPS al abrir el formulario y al guardar/enviar. **Enviar** exige coordenadas.
La geolocalización solo funciona en HTTPS o `localhost`.
