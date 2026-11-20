# Rutas críticas (las lee /smoke-check)

## Siempre
1. La solución compila sin warnings y `dotnet format --verify-no-changes` pasa.
2. `dotnet test` en verde, con al menos un test ejecutado.
3. El proyecto de Godot importa sin ERROR en modo headless.

## Cuando exista SimCli
4. `--seed <canónica> --days <corto>` termina, y dos ejecuciones dan el mismo hash.

## Cuando exista una escena principal
5. El juego arranca y muestra la escena principal (captura).

## Sistemas núcleo (se añaden al cerrar sus épicas)
