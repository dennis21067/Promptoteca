# Subir y compilar Promptoteca en GitHub

## A. Desde el navegador (sin instalar Git)
1. Descomprima `Promptoteca.zip` en una carpeta vacía.
2. En su repositorio vacío, pulse **uploading an existing file** (o **Add file → Upload files**).
3. Arrastre **el contenido** de la carpeta descomprimida, no la carpeta que lo contiene: `.github`, `assets`, `src`, `compilar.bat`, `README.md`, `GUIA_GitHub.md` y `.gitignore`.
4. Pulse **Commit changes** sobre la rama `main`.
5. Compruebe que existe `.github/workflows/build.yml`. Si no se subió, use **Add file → Create new file**, escriba como nombre `.github/workflows/build.yml`, pegue el contenido del fichero y confirme.

## B. Alternativa con Git
Sustituya USUARIO y REPOSITORIO, y ejecute dentro de la carpeta descomprimida:

    git init -b main
    git add .
    git commit -m "Promptoteca 1.0"
    git remote add origin https://github.com/USUARIO/REPOSITORIO.git
    git push -u origin main

## C. Descargar el ejecutable
1. Abra la pestaña **Actions** → **Compilar Promptoteca (Windows)**.
2. Si no hay ninguna ejecución, pulse **Run workflow**.
3. Cuando termine en verde, abra la ejecución y descargue **Promptoteca-windows** en la sección **Artifacts** (es un zip que contiene el `.exe`). Los artefactos caducan; por defecto a los 90 días.

## D. Publicar una versión permanente (opcional)
En **Releases → Draft a new release**, cree la etiqueta `v1.0.0` y publique solo la etiqueta. Con Git: `git tag v1.0.0` y `git push origin v1.0.0`. El workflow crea la Release y adjunta el `.exe`.
Si publica la Release a mano desde la web, el paso automático fallará porque ya existe; en ese caso use la opción con Git.

## Si algo falla
- **El paso de Release da error de permisos:** Settings → Actions → General → Workflow permissions → *Read and write permissions*.
- **Actions no está disponible:** descomprima el zip en un PC con Windows y haga doble clic en `compilar.bat`. El ejecutable queda en `dist\`.
- **Windows SmartScreen avisa al abrirlo:** es esperable en un ejecutable sin firma digital. **Más información → Ejecutar de todas formas**, solo si el fichero procede de su propio repositorio.

## Primera prueba en Windows
Elija una carpeta, guarde un prompt con tildes, edítelo (nueva versión), renombre una categoría y abra Créditos y Ayuda.

## Actualizar un repositorio que ya tiene la versión 1.0
1. Descomprima el nuevo zip.
2. **Add file → Upload files**, arrastre el contenido (sustituye los ficheros del mismo nombre) y confirme en `main`.
3. En **Actions**, descargue el nuevo artefacto y reemplace el `.exe`. Sus prompts no se modifican.
