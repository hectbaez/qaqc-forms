# QA/QC Forms

App en C# (**Blazor WebAssembly**, .NET 11) para llenar digitalmente los formularios de campo.
Corre 100 % en el navegador, por eso se puede publicar en **GitHub Pages**.

| Formulario | Documento |
|---|---|
| Torque Report | Form-QAQC-04 Rev. 2.0 |
| Insulation Resistance (Megger) | Form-QAQC-03 Rev. 1.0 |
| Continuity / Point to Point | Form-QAQC-02 Rev. 1.0 |

## Sitio publicado
https://hectbaez.github.io/qaqc-forms/

## Modo pruebas (datos en JSON)
- Los datos iniciales están en `wwwroot/data/users.json` y `wwwroot/data/submissions.json` (ficticios).
- Lo que se haga en la app (crear usuarios, guardar o enviar formularios) se guarda en el **localStorage del navegador**:
  no se comparte entre dispositivos ni usuarios y no cambia los JSON del repositorio.
- Menú **Datos de prueba** (admin): restablecer a los JSON originales o **exportar** el estado actual a JSON.
- Las contraseñas están en texto plano en `users.json`. **Solo pruebas**, sin seguridad real.

| Usuario | Contraseña | Rol / formularios |
|---|---|---|
| admin | Admin-Demo-2026! | Administrador (todo) |
| tecnico1 | Demo-1234! | Torque |
| tecnico2 | Demo-1234! | Megger, Point to Point |
| inactivo | Demo-1234! | Desactivado (no puede ingresar) |

## Idioma / Language
English y Español. El selector `EN | ES` está en el menú lateral (y en la pantalla de login). Por defecto usa el idioma del navegador y se recuerda la elección.
To add or change texts, edit `Services/Loc.cs`.

## Exportar a Excel / Export to Excel
Botón **Export Excel** en cada formulario y en la lista. Genera un `.xlsx` usando las plantillas originales
(`wwwroot/templates/torque.xlsx`, `megger.xlsx`, `ptp.xlsx`): solo se rellenan los valores, así que bordes, anchos, logo
e impresión quedan idénticos. Las plantillas se limpiaron de datos del proyecto, autores y rutas internas.

Límites de la plantilla: Torque 17 filas por hoja (2 hojas = 34 filas; si cabe en una se quita la hoja vacía); Megger 15 filas.
Si hay más filas, se exportan las primeras y se muestra un aviso.

## Coordenadas
Se capturan con la geolocalización del navegador al abrir el formulario y al guardar/enviar.
**Enviar** exige coordenadas. Requiere HTTPS (github.io lo es) o `localhost`.

## Desarrollo local
```
dotnet run --urls http://localhost:5005
```

## Versión anterior
La versión con servidor ASP.NET Core Razor Pages + archivos JSON está en el tag `server-razor-pages`.
