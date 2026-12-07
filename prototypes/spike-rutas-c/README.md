# SPIKE — NO PARA PRODUCCIÓN: campo local de la casa a escala (SP-6c)

Prototipo desechable de `docs/30-investigacion/spike-rutas-c.md`. Nunca entra en `src/`. C# puro (.NET 8), sin Godot ni NuGet. Base: el prototipo de SP-6b (`prototypes/spike-rutas-b/`), copiado y ampliado (base v1.1, ver `BASE-VERSION.txt`).

## Reproducir
Con la máquina inactiva y desde el propio worktree:

```
powershell -NoProfile -File prototypes\spike-rutas-c\scripts\medir-rutas-c.ps1
```

- `-Parte campos | dia | ritmo | guardar` lanza solo una parte; sin `-Parte`, todas (≈ 1 h en el portátil i7-13700HX).
- Compila en Release y lanza cada configuración en su propio proceso; cada resultado va a `resultados/<nombre>.txt`.
- **Es reanudable:** salta toda configuración que ya tenga su fichero. Para repetir una, borra su fichero.

Comandos sueltos (`dotnet prototypes\spike-rutas-c\sim\bin\Release\net8.0\Banco.dll <comando> ... --set tec_cauce_modo=1 --modo estimate --dilate 2 --out <fichero>`):

| Comando | Qué mide | Opciones |
|---|---|---|
| `rutasc-campos` | Comprobaciones 1a y 2: copia y construcción de cada campo de casa, rehacerlos todos con N hilos de fondo, copias del cambio diario, memoria de rutas | `--hilos-lista 1,2,4,16`, `--pasadas`, `--size`, `--r casas=<n>` |
| `rutasb-dia` | Jornada de 1.440 pasos con R1 y el campo de la casa: rutas, ocio, cola, campos, latencia de construcción, frontera, hash | `--hilos`, `--hilos-campo`, `--ritmo 50`, `--pasadas`, `--sin-cambios`, `--r clave=valor,...` |
| `rutasb-guardar` | Guardar y cargar en los 5 cortes de SP-6b, con los campos de las casas | las de `rutasb-dia` |

Parámetros nuevos de `--r` (en `sim/rutas.params.json`): `house_field_mode` (0 sin campo, 1 un campo «desde» por casa, 2 pareja «hacia» + «desde»), `house_field_radius_m` (250), `shift_stagger_steps` y `leisure_stagger_steps` (15; 1 = sin desfase), `casas` (350), `radio_casas_m` (400), `flow_field_delay_steps` (270).

## Qué cambia respecto a SP-6b
- `sim/Router2.cs`: ranuras de campo por casa (las mismas reglas de D11: copia, construcción en segundo plano, paso fijo, invalidación, restauración al cargar); ranuras compartidas buscadas por clave; invalidación por sectores tocados (exacta por celda); latencia de cada construcción; el ocio sirve sus tramos con el campo de la casa antes del lote (`LeisureStep`).
- `sim/Colony.cs`: colonos repartidos por igual entre las casas; desfase de R1 en el turno (420, 840) y en el ocio (1080).
- `sim/Bench2.cs`: comando `rutasc-campos` y las cifras nuevas del resumen de la jornada.

## Simplificaciones (ver la ficha)
- Los colonos no andan: su posición es la del horario. En la jornada, a las 18:00 todos vienen del puesto.
- Carga de ADR-0015/0028 sintética; crecida, barro y camino con guion fijo; el terreno no cambia de cota.
- Una sola máquina (portátil, referencia provisional R3), que no es el equipo de referencia de ADR-0002 P9.
