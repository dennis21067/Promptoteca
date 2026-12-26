# Promptoteca

Biblioteca local de prompts para la trazabilidad de interacciones con IA.
Desarrollo: Dennis Denis Ávila · Instituto Cubano de Biodiversidad.

## Requisitos
Windows 10 (1903 o posterior) u 11, que incluyen .NET Framework 4.8. Sin instalación: basta el `.exe`.

## Compilación
- **GitHub Actions:** cada `push` a `main` genera el artefacto `Promptoteca-windows`. Una etiqueta `v*` publica además una Release.
- **Local:** doble clic en `compilar.bat`; el ejecutable queda en `dist\`.

## Formato de los datos
Un fichero `.txt` (UTF-8) por prompt, todos en la carpeta elegida:

    Investigación__2026-12-25_0930__Claude.txt   (categoría__fecha__IA)

La cabecera contiene fecha, IA, modelo, categoría, título, sellos de guardado y modificación y, si procede, `VersionDe`.
El nombre del fichero no cambia al editar o renombrar categorías; **la cabecera es la fuente autorizada**.
Sin categoría elegida, el prompt se guarda en `Otros`. Las listas de categorías e IA (editables desde la app) se guardan en `_categorias.cfg` e `_ias.cfg`, en la misma carpeta.

## Alcance
Registro documental, no prueba forense: los ficheros son editables fuera de la app.
