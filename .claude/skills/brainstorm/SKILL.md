---
name: brainstorm
description: "Explora ideas con el usuario: para el juego entero, un sistema o un subsistema. Propone direcciones, bucles y pilares; el usuario decide. Nunca escribe la descripción del juego, que es del usuario."
argument-hint: "[tema: juego | <sistema> | <sistema>/<subsistema> | idea libre]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, WebSearch, AskUserQuestion
model: sonnet
---

# Brainstorm

Ayuda a pensar, no a decidir. En The Grass la descripción del juego la escribe el usuario (`docs/00-vision/descripcion-del-juego.md`). Esta skill **solo la lee** y propone ideas que el usuario puede llevar a su descripción con sus palabras.

Motor y plataforma ya están decididos (Godot 4 + C#, PC): no se preguntan.

## Reglas del proyecto
- Lee `CLAUDE.md` antes de empezar.
- Nunca edites `docs/00-vision/descripcion-del-juego.md` ni un documento con `estado: aprobado`.
- Lo que no esté claro se marca `[PREGUNTA]` y se pregunta. No se inventa.
- Antes de escribir cada archivo: "¿Puedo escribir `<ruta>`?". Sin un sí explícito, no se escribe.
- Facilitas; el usuario decide. Pregunta en cada fase; nunca generes todo de golpe.
- **Datos de mercado:** toda afirmación sobre el mercado (ventas, tendencias, público) cita su fuente o dice "no investigado". Nunca un número de memoria.

## Inicio
1. Lee la descripción del juego, `docs/00-vision/pilares.md` y `glosario.md` si existen, y, si el tema es un sistema, su carpeta en `docs/10-sistemas/`. Lee por secciones (Grep `^#` y lectura por rangos).
2. Lo que se proponga no puede contradecir la descripción ni un documento aprobado sin señalarlo como tal.

## Fase 1: Entender qué se busca
Pregunta en texto libre qué quiere explorar y qué le atrae (un momento de otro juego, una sensación, un problema de diseño concreto). Resume en 3-5 frases y confírmalo.

## Fase 2: Tres direcciones
Propón **tres** direcciones distintas, cada una con:
- Nombre y una frase.
- Verbo central del jugador (construir, canalizar, cultivar…).
- Gancho: "como X, y además Y".
- Estética MDA principal.
- Coste aproximado (pequeño, medio o grande) y mayor riesgo, en una frase cada uno.
- Relación con los sistemas núcleo (economía, ciudadanos, recursos, agua y energía, mapa) y con las inspiraciones (Workers & Resources, Banished, SimCity).

Pregunta: elegir una, combinar, o pedir otras. No empujes hacia ninguna.

## Fase 3: Bucles (si el tema es el juego o un sistema con decisiones del jugador)
Para la dirección elegida: bucle de 30 segundos, de 5 minutos, de sesión y de progresión, y motivación (autonomía, competencia, relación).

## Fase 4: Pilares (solo si el tema es el juego entero)
Propón 3-5 pilares (nombre, definición en una frase y prueba de diseño: "entre X e Y, este pilar elige __") y 3 o más antipilares. Pregunta hasta que el usuario los fije o los descarte.

## Fase 5: Escribir
Muestra el resultado completo y pregunta qué guardar:
- Ideas exploradas → `docs/30-investigacion/brainstorm-<tema>-<AAAA-MM-DD>.md` (o `investigacion/` del subsistema si el tema es un subsistema), con cabecera `estado: borrador`.
- Pilares → `docs/00-vision/pilares.md` con `estado: borrador`. Si ya existe, propón los cambios como diferencia y pide OK. Si está aprobado, no se toca.
- Nada va a `descripcion-del-juego.md`. Si algo debería estar allí, díselo al usuario para que lo escriba él.

Cabecera de cada documento:
```yaml
---
titulo: <título>
sistema: <sistema>/<subsistema> | transversal
estado: borrador
fecha: <AAAA-MM-DD>
relacionados: [docs/00-vision/descripcion-del-juego.md]
---
```

## Siguiente paso
- Si el usuario amplía su descripción: `/propagate-design-change` y, después, `/desglosar-vision`.
- Si es un subsistema: `/design-system <sistema>/<subsistema>`.

Si la conversación se alarga antes de escribir, avisa de que lo no guardado solo vive en esta conversación.
Verdict: **COMPLETE** — ideas exploradas (y archivos escritos, si se aprobaron).
