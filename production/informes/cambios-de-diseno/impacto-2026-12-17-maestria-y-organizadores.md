---
titulo: "Propuesta de cambio de diseño: maestría, técnicas y organizadores"
sistema: colonos
estado: borrador
fecha: 2026-12-17
relacionados:
  - docs/00-vision/pilares.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/colonos/trabajo/especificacion.md
  - docs/10-sistemas/produccion/zonas/especificacion.md
  - docs/10-sistemas/logistica/transporte/especificacion.md
---

# Maestría, técnicas y organizadores

Propuesta. **No se ha aplicado nada.** Se aplica en modo admin cuando el usuario la apruebe.

## 1. Decisiones del usuario (2026-12-17)

### Atributos y oficio
- D1. Cuatro atributos innatos: **Cuerpo** (declina con la edad), **Manos**, **Cabeza** y **Salud**.
- D2. Al nacer, cada uno es una ponderación de padre y madre, con el peso sorteado por atributo y algo de azar.
- D3. Los atributos no suben trabajando: deciden la velocidad de aprendizaje. Desaparece la herencia de lo practicado.
- D4. Lo que crece es el oficio, con tres niveles: **aprendiz, oficial y maestro**.

### Maestría y tecnología
- D5. Un maestro hace que se **intuya** una técnica; un investigador la **descubre** con ese maestro (algunas piden además un libro).
- D6. La técnica solo se **ejerce** mientras viva alguien con el nivel, y se **afianza** cuando la dominan varios.
- D7. Si muere el último que sabe, la técnica **se duerme** y vuelve cuando otro alcanza el nivel. No se reinvestiga.
- D8. MVP: 3 o 4 técnicas bloqueadas solo por nivel, sin investigador ni biblioteca.

### Puestos y organización
- D9. Al principio la asignación es **manual y obligatoria**: una persona a un edificio o zona, hasta que el jugador la cambie.
- D10. Sin organizador, **el propio trabajador acarrea**: dentro de su zona, entre zonas y hacia las obras. Acarrear le quita tiempo de producir.
- D11. Una **oficina con organizador** habilita en su zona la asignación automática y los porteadores internos. Los porteadores entre zonas llegan con una zona de logística con organizador. Más adelante se podrá construir un **almacén central**.
- D12. Palanca de enseñanza por zona: **producir / equilibrado / formar**.
- D13. Si muere el organizador, cada uno sigue en su puesto, nadie cubre vacantes y no hay porteadores hasta nombrar a otro.
- D14. **Organizar es un oficio.** El nivel limita el tamaño de zona que puede llevar; su nivel y sus atributos dan pluses (por ejemplo, de productividad).
- D15. El pilar 2 se reescribe (sección 3).

## 2. Impacto

Búsqueda por referencias y por texto en especificaciones, `pruebas.md`, registro TR, ADR, `data/`, `src/` e historias. Lo que no coincide con la búsqueda queda fuera de esta comprobación.

### Probablemente obsoleto

| Documento | Suponía | Ahora | Alcance |
|---|---|---|---|
| `atributos-y-habilidades` + pruebas | 10 atributos que crecen con la práctica; herencia de lo practicado (reglas 1-7, F1-F3, F7) | D1-D4 | Reescritura. Se conservan la curva de habilidad (F4), el desuso (F5), los días de práctica (F6) y el oficio previo |
| `colonos/trabajo` + pruebas | «Por defecto todo es automático» (reglas 10, 11, 23, 31); aprendices por constante global (regla 13); campamento que emplea solo (regla 30) | D9, D11-D14 | Grande. Lo automático se conserva, pero pasa a ser por zona y condicionado a organizador. Los fijados pasan a ser el caso normal |
| `logistica/transporte` + pruebas | Porteadores desde el día 1, también del campamento (reglas 2 y 5) | D10, D11 | Medio. Regla nueva de acarreo propio; puestos de acarreo condicionados |
| `produccion/zonas` + pruebas | «Lo que nunca debe sentir: que tiene que asignar colonos a mano»; regla 13 | D9, D11, D12, D14 | Medio. Organizador, alcance, palanca |

### Revisar

| Documento | Qué |
|---|---|
| `construccion/obras` + pruebas | Tabla de atributos por tipo de tramo; técnicas por nivel; material que trae el propio constructor |
| `construccion/edificios` + pruebas | Edificio nuevo: oficina |
| `produccion/recoleccion`, `produccion/mineria`, `produccion/procesos-y-subproductos`, `agricultura/cultivos` + pruebas | Atributos por proceso. Los que hoy tienen Fuerza + Resistencia quedan con Cuerpo dos veces, y la validación exige principal distinto de secundario |
| `colonos/transporte` | Velocidad efectiva pasa a salir de Cuerpo |
| `logistica/transporte` F1 | La capacidad de carga sale de Fuerza; pasa a Cuerpo |
| `colonos/ciclo-de-vida` + pruebas | Herencia. El riesgo por Salud no cambia |
| `colonos/salud`, `colonos/ocio`, `colonos/necesidades` | Referencias a atributos y a puestos automáticos |
| `partida/inicio-y-fin` | El primer día hay que asignar a los fundadores; comprobar que se llega a recolectar antes del día 26-28 (caso 7) |
| `interfaz/capas-de-informacion` (panel del colono) + pruebas, `interfaz/avisos` | 4 atributos, nivel de oficio, asignar desde la ficha, personas sin trabajo, técnicas dormidas |
| `logistica/caminos`, `agua/riego`, `agua/obras-hidraulicas` | Menciones a acarreo, atributos o puestos genéricos |
| `mapa-de-sistemas.md`, `trazabilidad-borradores.md` | Dependencias nuevas: tecnologías e investigación dependen de la maestría |
| Borrador `tech-tree.md` | La práctica acumulada deja de ser una barra colectiva por dominio y pasa a estar en personas; técnicas que se duermen. Exploración ya estaba descartada (D22) |
| Registro TR | TR-atrib-001 a 004, TR-trab-*, TR-ltrans-002. Requisitos nuevos para organizadores y técnicas |
| ADR-0015, ADR-0028 | Asignación de puestos y de porteadores: ahora acotada por zona con organizador. Probablemente nota, no sustitución |
| ADR-0002, 0004, 0005, 0014 | Menciones menores (orden de procesos, numérico, propósitos de azar, velocidad) |

### Sin efecto
- **Código:** no hay implementación de atributos, trabajo, zonas ni logística de porteadores. `IDeclineAges` e `IHealthInputs` siguen valiendo (Cuerpo declina, Salud se mantiene).
- **`data/`:** no hay datos de atributos ni de puestos que cambiar.
- **Épicas e historias:** no hay épica de ninguno de los cuatro sistemas principales. Seis historias de infraestructura enlazan estas especificaciones; ninguna parece depender de lo cambiado.

## 3. Textos propuestos para documentos aprobados

### `pilares.md`, pilar 2

**Enunciado, antes:**
> El jugador diseña redes, zonas y prioridades; los colonos y la naturaleza responden. No se ordena el resultado, se crean las condiciones.

**Después:**
> El jugador diseña redes, zonas, prioridades e instituciones; los colonos y la naturaleza responden. Al principio organiza él a las personas; a medida que la colonia crece, construye lo que hace que se organicen solas. No se ordena el resultado, se crean las condiciones.

**«Qué significa», antes:**
> - Los colonos se asignan solos al puesto que mejor encaja y el jugador no mueve recursos a mano (Desc §3, §6). El jugador no **necesita** microgestionar colonos individuales: la asignación es automática; si quiere, puede fijar cupos y colonos a mano (decisión del usuario, 2026-11-27).
> - (P) Asignar un colono a mano es opcional y nunca necesario para que la colonia funcione (decisión del usuario, 2026-11-27).

**Después:**
> - El jugador no mueve recursos a mano. Sí asigna personas a edificios y zonas mientras esa zona no tenga organizador; con organizador, la asignación es automática y puede intervenir si quiere (decisión del usuario, 2026-12-17).
> - Ninguna colonia grande debe exigir microgestión de personas: la salida es siempre construir organización.

**Prueba de diseño, corolario, después:**
> Corolario (P): entre una opción por colono y una política por zona, edificio o prioridad, elegimos la política, salvo en la asignación de puestos de una zona sin organizador.

**«No cumple», antes:**
> - Marcar a un colono "en descanso", o que la colonia **exija** reasignaciones a mano para funcionar (…)

**Después:**
> - Marcar a un colono "en descanso", o que una zona **con organizador** exija reasignaciones a mano para funcionar.

### `pilares.md`, anti-pilar

- Antes: `Sin microgestión **obligatoria** de colonos individuales.`
- Después: `Sin microgestión de colonos individuales que **crezca con la colonia**: lo que al principio se hace a mano se delega construyendo organización.`

### `descripcion-del-juego.md` (del usuario; solo se edita si lo pide)

- §3, Día a día. Antes: «Los colonos se asignan a los puestos y ejecutan el trabajo; los transportistas unen los almacenes.»
  Después: «Al principio el jugador asigna a los colonos a edificios y zonas, y cada uno acarrea lo suyo. Con oficinas y organizadores, los colonos se asignan solos y aparecen los transportistas.»
- §6, Necesidades y trabajo. Antes: «Se asigna automáticamente al puesto que mejor encaja con sus atributos (…) pero nunca lo necesita.»
  Después: «En una zona con organizador se asigna automáticamente al puesto que mejor encaja; sin organizador, lo asigna el jugador.»
- §6, Núcleo (D9). Antes: «Los atributos, con herencia parcial de los padres, crecen con la práctica.»
  Después: «Los atributos se heredan de padre y madre y marcan lo rápido que se aprende. Lo que crece con la práctica es el oficio, hasta la maestría.»

Las especificaciones de sistemas no llevan aquí el texto final: cuatro son reescrituras. Se redactan al aplicar y se revisan como diff.

## 4. Preguntas abiertas

Ninguna. Las tres de la propuesta las cerró el usuario el 2026-12-17:

- D16. **Campamento inicial** (era la pregunta 1; sustituye a trabajo, regla 30). Es una zona sin organizador más: se asigna a mano y no admite oficina.
- D17. **Obras** (era la pregunta 2). Se asignan personas a una cuadrilla, que va a las obras por prioridad. Su sitio es una zona con sus edificios, la **compañía de construcción y mantenimiento** (amplía el dominio construcción de trabajo, regla 29). Lectura a confirmar al aprobar: hasta que la compañía esté construida, la cuadrilla sale del campamento, porque alguien tiene que levantarla. El **mantenimiento** (qué se deteriora y cómo se repara) no está especificado: queda anotado y se diseña aparte.
- D18. **Personas sin trabajo** (era la pregunta 3; matiza trabajo, pregunta 7). Sin aviso emergente, con un contador fijo «N sin trabajo» que abre la lista.

## 5. A resolver al aplicar (no necesita decisión ahora)
- Alcance de un organizador. Punto de partida: su zona urbana y las zonas de explotación asignadas a ella.
- Umbrales de aprendiz, oficial y maestro. Con 10 h reales por año a 1x, las técnicas del MVP deben estar al alcance de un oficial, o no se verán.
- Cuáles son las 3 o 4 técnicas del MVP.
- Qué atributos ponderan el plus del organizador y con qué topes.
- SimCli y soak no tienen jugador: necesitarán un guion de asignaciones, o la colonia se quedará parada y morirá hacia el día 41.
- El almacén central queda anotado, sin diseñar.
- Revisión del `technical-director` sobre ADR-0015 y ADR-0028 antes de aplicar: no se ha pasado todavía.

## 6. Orden de aplicación sugerido
1. Pilares (y la descripción, si el usuario lo pide).
2. Atributos y habilidades.
3. Trabajo, zonas y logística, juntas: se citan entre sí.
4. El resto de la tabla «Revisar».
5. Registro TR, notas en ADR, índices y `/review-all-gdds desde-la-ultima`.
