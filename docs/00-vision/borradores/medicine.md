
> **Nota de actualización (2026-11-21).** Borrador de entrada. Donde choca con `docs/00-vision/descripcion-del-juego.md`, manda la descripción. El destino de cada sección está en `docs/10-sistemas/trazabilidad-borradores.md`. En este archivo:
> - No se simula agua contaminada (D12, D13). Las letrinas dan saneamiento sin agua y afectan a la salud por higiene local. Afecta a «Letrina e Higiene» y a la fila de Agua de «Relación con Otros Sistemas».
> - La exploración se aplaza (D22): por ahora no hay plantas ni enfermedades traídas de expediciones.
> - Los IDs de tecnología (MD-00…) pasarán a IDs de texto estables (D17); hay una colisión MD-06/MD-07 que resolver en el catálogo.
> - **Añadido el 2026-11-21 (tarde).** Tampoco valen las demás menciones al agua contaminada: «Agua de fuente contaminada» en «Lo que aumenta el riesgo de enfermar» y la causa «agua contaminada» de la infección gastrointestinal (D12, D13). Queda la falta de acceso al agua; la infección viene de alimento en mal estado o de higiene local.
> - No existe una «contaminación residual» del colapso (D32): «Punto de Partida» y «Factores que Determinan la Esperanza de Vida» la citan. El humo y el polvo son condiciones locales, y los residuos no recogidos se acumulan donde se producen con efectos por higiene, suelo, plagas y ánimo (D33).
> - La cuarentena por colono roza «sin microgestión» (§9); la especificación prefiere una política por zona o edificio.
> - MD-12 Amapola: sin mecánica de adicción (las adicciones están fuera de alcance, §9).

## Concepto Central

La medicina opera en dos registros que el jugador debe gestionar simultáneamente:

1. **Preventivo:** las condiciones de vida de la colonia (nutrición, higiene, temperatura, hacinamiento, entorno) determinan qué tan frecuentemente enferman los colonos.
2. **Reactivo:** cuando un colono enferma o se lesiona, alguien tiene que atenderlo con los recursos y el conocimiento disponibles.

Una colonia bien gestionada enferma poco. Una mal gestionada enferma constantemente, y sin infraestructura médica las consecuencias se acumulan hasta ser letales.

El sistema no pretende ser una simulación médica realista — pretende que el jugador sienta que sus decisiones (¿construyo una letrina antes que otro almacén? ¿separo al colono que tose?) tienen consecuencias humanas.

---

## Dos Conceptos de Salud

Es importante distinguir dos cosas que en el juego se llaman "salud" pero son distintas:

### Atributo Salud (1–100) — capacidad innata
El atributo Salud de un colono (ver `colonist-attributes.md`) mide su **robustez inmunológica y velocidad de recuperación** a largo plazo. Es un valor relativamente estable que sube muy lentamente con la práctica y tiene herencia genética. Un colono con Salud 80 enferma menos frecuentemente y se recupera más rápido que uno con Salud 30.

### Estado de Salud Actual — condición día a día
El estado de salud actual es la condición presente del colono: está sano, está herido, está enfermo, está en recuperación. Este estado cambia con los eventos y determina si el colono puede trabajar y a qué capacidad.

```
SANO          → trabaja al 100%
HERIDO LEVE   → trabaja al 70%, necesita atención básica
ENFERMO LEVE  → trabaja al 50%, puede contagiar
HERIDO/ENFERMO GRAVE → no trabaja, necesita atención urgente
CRÍTICO       → no trabaja, puede morir sin tratamiento
```

---

## Factores de Riesgo

### Lo que aumenta el riesgo de enfermar

| Factor | Efecto |
|---|---|
| **Dieta pobre o sin variedad** | Carencia de vitaminas → riesgo de enfermedad x2 (ver `cooking.md`) |
| **Agua de fuente contaminada o sin acceso a agua limpia** | Riesgo de enfermedades gastrointestinales |
| **Hacinamiento** (muchos colonos en poco espacio) | Propagación acelerada de enfermedades contagiosas |
| **Sin letrina ni gestión de residuos** | Riesgo de enfermedades fecal-orales |
| **Trabajo en condiciones extremas** (humo, polvo, frío, calor) | Enfermedades ocupacionales graduales |
| **Colono angustiado prolongado** | El sistema inmune se debilita: +riesgo de enfermar (ver `colonist-mood.md`) |
| **Convivencia con animal enfermo** | Posible contagio zoonótico |
| **Baja biodiversidad en el entorno** | Sin fauna reguladora → plagas de insectos → vectores de enfermedad |

### Lo que reduce el riesgo de enfermar

| Factor | Efecto |
|---|---|
| **Dieta completa (5 categorías)** | −15% riesgo de enfermedad |
| **Agua limpia garantizada** | Elimina riesgo gastrointestinal |
| **Letrina y gestión de residuos** | −20% riesgo general en la zona de vivienda |
| **Colono con atributo Salud alto** | Resistencia base mayor |
| **Alimentos con propiedades medicinales habituales** (ajo, hierbas) | Pequeña reducción continua del riesgo |
| **Entorno verde y bien ventilado** | Leve mejora de la salud respiratoria |
| **Temperatura confortable** | Sin estrés térmico = mejor inmunidad |

---

## Tipos de Afecciones

### Lesiones (traumáticas)

Causadas por accidentes laborales o de expedición. La probabilidad depende del tipo de trabajo y la experiencia del colono.

| Lesión | Causa probable | Gravedad | Tratamiento |
|---|---|---|---|
| **Herida cortante leve** | Tala, carpintería, cocina | Leve | Vendaje limpio. Cura solo |
| **Herida abierta profunda** | Accidente grave, expedición | Grave | Vendaje + desinfectante. Sin tratamiento → infección |
| **Fractura** | Caída, accidente de construcción | Grave | Ferulación. Sin tratamiento → consolidación incorrecta (secuela) |
| **Quemadura** | Forja, horno, incendio | Variable | Vendaje con miel o ungüento. Grave: cauterización |
| **Luxación** | Esfuerzo físico extremo | Leve–Media | Reducción manual (médico con destreza) |
| **Hemorragia severa** | Accidente grave | Crítica | Torniquete + cauterización. Sin tratamiento → muerte |

### Enfermedades Infecciosas

Se propagan entre colonos. La velocidad de propagación depende de la densidad de convivencia, la higiene y si se aplica cuarentena.

| Enfermedad | Vía de contagio | Síntomas en juego | Gravedad | Tratamiento |
|---|---|---|---|---|
| **Infección gastrointestinal** | Agua o alimento contaminado | −40% rendimiento, deshidratación | Media | Agua limpia, reposo, hierbas digestivas |
| **Fiebre infecciosa** | Contacto con enfermo | −60% rendimiento, riesgo de complicaciones | Media–Alta | Reposo, reducción de fiebre (sauce), hidratación |
| **Infección de herida** | Herida sin tratar | Puede derivar en sepsis | Alta | Limpieza, desinfectante (alcohol), vendaje |
| **Enfermedad respiratoria** | Aire viciado, polvo, humo industrial | −30% rendimiento, contagiosa | Leve–Media | Reposo, aire limpio, infusiones |
| **Brote epidémico** | Contagio masivo sin cuarentena | Múltiples colonos afectados simultáneamente | Variable | Cuarentena obligatoria, tratamiento individual |

### Enfermedades Crónicas y Ocupacionales

Se desarrollan lentamente por exposición prolongada a condiciones dañinas. No son contagiosas pero son difíciles de revertir.

| Afección | Causa | Efecto a largo plazo |
|---|---|---|
| **Enfermedad pulmonar** | Trabajo prolongado en zonas con humo (carbón, forja) sin protección | Reducción permanente del atributo Salud. Resistencia reducida |
| **Daño articular** | Trabajo físico extremo durante décadas (tala, minería) en colonos mayores | Velocidad y Fuerza reducidas en edad avanzada |
| **Desnutrición crónica** | Dieta deficiente mantenida durante estaciones | Todos los atributos físicos reducidos temporalmente. Reversible con dieta correcta |
| **Intoxicación** | Exposición a humos metálicos (fundición sin ventilación) | Reducción temporal o permanente de atributos según duración |

### Enfermedades por Carencia Nutricional

Directamente vinculadas al sistema de cocina (ver `cooking.md`):

| Carencia | Tiempo sin categoría | Efecto médico |
|---|---|---|
| Sin proteína >3 semanas | Masa muscular reducida | Fuerza y Resistencia −20% |
| Sin vitaminas >3 semanas | Sistema inmune debilitado | Riesgo de enfermedad x2 |
| Sin grasa >4 semanas en invierno | Sin reserva calórica | Frío extremo puede ser letal |

---

## Propagación y Epidemias

Las enfermedades contagiosas se propagan entre colonos que comparten espacio. El sistema calcula el riesgo de contagio en función de:

- **Proximidad física:** colonos que trabajan juntos o viven en el mismo edificio.
- **Duración del contacto:** más horas juntos = mayor riesgo.
- **Higiene del espacio:** zonas con letrina y limpieza reducen la transmisión.
- **Atributo Salud** de cada colono: el que tiene Salud alta resiste mejor el contagio.

### Cuarentena

La cuarentena es la herramienta principal para detener la propagación. El jugador puede declarar cuarentena sobre un colono o un edificio:

- El colono en cuarentena se aísla en un espacio designado (zona de cuarentena o habitación separada).
- No trabaja, no socializa, no contagia.
- El aislamiento penaliza su ánimo, pero previene el brote masivo.
- La cuarentena puede aplicarse sin tecnología desbloqueada — es una decisión de gestión, no una mejora tecnológica.

### Escenario de epidemia

Si una enfermedad contagiosa no se detecta o no se aísla a tiempo:
1. El primer colono enferma → leve síntoma, puede pasar desapercibido.
2. En las siguientes jornadas, los colonos próximos empiezan a mostrar síntomas.
3. Si supera un umbral (~20% de la colonia afectada simultáneamente), el juego notifica una **alerta de epidemia**.
4. Sin cuarentena ni tratamiento, la enfermedad sigue propagándose y los casos graves pueden morir.

Una epidemia no gestionada puede matar a una fracción significativa de la colonia — uno de los escenarios de crisis más graves del juego.

---

## Infraestructura Médica

### Sin infraestructura (early game)

Antes de tener ninguna estructura médica, los colonos enfermos o heridos simplemente descansan en casa. Sin atención activa:
- Las lesiones leves curan solas (lentamente).
- Las lesiones graves tienen alta probabilidad de complicarse.
- Las enfermedades siguen su curso sin acortarse.

### Zona de enfermería (mid early game)

```
ZONA ENFERMERÍA
├── Edificio: enfermería
│   ├── Activo: camillas (1 por cada 2 pacientes máximo)
│   ├── Activo: almacén de medicamentos
│   └── Activo: mesa de trabajo médico (preparación de remedios)
└── Subzona: jardín medicinal (opcional — plantas medicinales cultivadas)
```

Con una enfermería:
- Un colono asignado como **médico** atiende a los pacientes.
- Los tratamientos básicos (vendajes, infusiones) son posibles.
- La velocidad de recuperación mejora notablemente.
- Capacidad limitada: si hay más enfermos que camillas, los sobrantes esperan.

### Hospital (mid-late game)

```
ZONA HOSPITAL
├── Edificio: hospital
│   ├── Activo: sala de pacientes (más camillas)
│   ├── Activo: quirófano (cirugía — tecnología avanzada)
│   ├── Activo: laboratorio de remedios
│   ├── Activo: farmacia (almacén clasificado de medicamentos)
│   └── Activo: sala de cuarentena (separada del resto)
└── Subzona: jardín medicinal ampliado
```

Con un hospital:
- Mayor capacidad de pacientes simultáneos.
- Cirugía posible (trepanación, MD-06).
- Producción de remedios más complejos.
- La sala de cuarentena integrada facilita el aislamiento sin separar físicamente al enfermo de la atención médica.

### Letrina e Higiene

La letrina no es infraestructura médica en sentido estricto, pero tiene el mayor impacto preventivo del juego:

- Una **letrina básica** (hoyo excavado + estructura de madera) reduce el riesgo de enfermedades gastrointestinales en −30% para los colonos que la usan.
- Una letrina por cada 8–10 colonos es suficiente.
- Sin letrinas, los residuos contaminan el suelo y el agua cercana.
- Tecnología avanzada: letrina con fosa séptica, o conectada al sistema de desagüe.

---

## Herboristería y Plantas Medicinales

Las plantas medicinales son la fuente de tratamientos desde el inicio del juego. No requieren tecnología avanzada — solo conocimiento y recolección.

### Plantas disponibles en el oasis inicial

| Planta | Parte usada | Preparación | Efecto médico |
|---|---|---|---|
| **Sauce** (corteza) | Corteza | Infusión | Analgésico, antipirético (reduce fiebre) |
| **Milenrama** | Flores y hojas | Cataplasma, infusión | Hemostático — detiene sangrados menores |
| **Llantén** | Hojas | Cataplasma fresca | Cicatrizante, antiinflamatorio local |
| **Ajo** | Bulbo | Crudo o en preparación | Antibacteriano leve, preventivo general |
| **Miel** | Directamente | Apósito | Antiséptico natural para heridas |

### Plantas descubribles en expedición

| Planta | Propiedades | Dónde encontrarla |
|---|---|---|
| **Lavanda** | Calmante, antiséptica leve | Matorral seco |
| **Tomillo** | Antifúngico, antiséptico | Matorral seco |
| **Amapola** | Analgésico potente. Uso controlado (riesgo si mal usado) | Variable |
| **Valeriana** | Sedante, mejora el descanso de enfermos | Zonas húmedas |
| **Equinácea** (o equivalente) | Estimula el sistema inmune | Variable |
| **Otras** | Propiedades por descubrir | Cualquier bioma |

El **Herbario escrito** (MD-07) es la tecnología que permite preservar y transmitir este conocimiento entre generaciones de colonos. Sin él, si muere el único colono que conocía una planta, ese conocimiento se pierde.

### Preparación de remedios

Los remedios no se usan directamente de la planta — requieren preparación:

```
Planta recolectada [bruto]
  ↓ secado / maceración / infusión
Remedio preparado [aplicable]
  → Infusión (beber): efectos internos
  → Cataplasma (aplicar en herida): efectos locales
  → Tintura (alcohol + planta): mayor concentración, mayor durabilidad
```

La preparación requiere el activo funcional **mesa de trabajo médico** en la enfermería y un colono con suficiente Conocimiento Natural para no estropear el proceso.

---

## El Médico

El médico es el colono asignado a la enfermería u hospital.

| Atributo | Efecto |
|---|---|
| **Inteligencia** | Diagnóstico correcto. Un médico inteligente identifica la enfermedad antes y elige el tratamiento adecuado |
| **Destreza** | Calidad de los procedimientos físicos (vendajes, cirugía, preparación de remedios) |
| **Empatía** | Los pacientes se recuperan más rápido bajo su cuidado. Reduce el impacto de ánimo de estar enfermo |
| **Conocimiento Natural** | Efectividad de los remedios herbales. Identifica las propiedades de plantas nuevas |

Un médico con alta Inteligencia y Empatía marca una diferencia enorme en una colonia — uno de los roles más valiosos a largo plazo.

**Sin médico asignado:** los colonos enfermos se recuperan solos pero mucho más lentamente y con mayor riesgo de complicaciones. La infraestructura médica sin un médico funciona a mitad de capacidad.

---

## Relación con Otros Sistemas

| Sistema | Relación |
|---|---|
| **Atributos** (`colonist-attributes.md`) | El atributo Salud determina la resistencia base. Empatía e Inteligencia son clave para el médico |
| **Ánimo** (`colonist-mood.md`) | Enfermedad = penalización de ánimo alta. Ánimo muy bajo → riesgo de enfermar |
| **Cocina** (`cooking.md`) | Dieta variada reduce el riesgo. Alimentos medicinales tienen efecto preventivo. Carencias nutricionales causan enfermedades |
| **Ecología** (`ecology.md`) | Humo industrial penaliza la salud de colonos adyacentes. Alta biodiversidad reduce vectores de enfermedad |
| **Agua** (`water.md`) | Sin agua limpia → enfermedades gastrointestinales. La letrina no debe estar cerca de fuentes de agua |
| **Exploración** (`exploration.md`) | Las expediciones traen plantas medicinales nuevas. También pueden traer enfermedades de fuera |
| **Árbol tecnológico** (`tech-catalog.md`) | Dominio 8: MD-00 a MD-07. Desbloquea tratamientos progresivamente más efectivos |

---

## Decisiones de Diseño Tomadas

| # | Decisión | Elección |
|---|---|---|
| MD-01 | Dos conceptos de salud | Atributo Salud (capacidad innata, 1–100) vs. Estado de salud actual (condición diaria) |
| MD-02 | Medicina preventiva | Nutrición, higiene (letrina), temperatura y entorno determinan la frecuencia de enfermedad |
| MD-03 | Medicina reactiva | Enfermería y hospital como infraestructura. Médico como rol clave |
| MD-04 | Letrina | Mayor impacto preventivo del juego. −30% riesgo gastrointestinal. 1 por cada 8–10 colonos |
| MD-05 | Cuarentena | Disponible sin tecnología. Es una decisión de gestión del jugador |
| MD-06 | Propagación | Proximidad + duración de contacto + higiene del espacio + Salud individual |
| MD-07 | Epidemias | Posibles si no se detecta a tiempo. Alerta al superar ~20% de colonos afectados |
| MD-08 | Herboristería | Disponible desde el inicio. Plantas del oasis + descubribles en expedición |
| MD-09 | Herbario escrito | Preserva el conocimiento médico entre generaciones. Sin él, el conocimiento se pierde con el colono |
| MD-10 | Remedios | Requieren preparación (no uso directo). Mesa de trabajo médico + Conocimiento Natural |
| MD-11 | Enfermedades ocupacionales | Sí — exposición crónica a humo, polvo, frío extremo tiene consecuencias graduales |
| MD-12 | Amapola | Analgésico potente con riesgo de mal uso. Requiere conocimiento médico para uso correcto |
| MD-13 | Expediciones y enfermedades | Las expediciones pueden traer enfermedades de fuera (vector de introducción de nuevos brotes) |

---

---

## Demografía y Esperanza de Vida

Este es uno de los sistemas más importantes del juego. La **esperanza de vida** no es un número fijo — es una estadística emergente de las condiciones de la colonia que el jugador ve mejorar conforme mejora su gestión.

### Punto de Partida

Al inicio de la partida, la esperanza de vida de la colonia es **~55 años**. Es una cifra dura, pero coherente con el mundo: contaminación ambiental residual del apocalipsis, nutrición precaria, ausencia de infraestructura médica y condiciones de vida extremas.

Los 12 colonos iniciales tienen edades distribuidas entre 16 y 45 años. No hay ancianos: en este mundo, llegar a los 55 ya es notable.

### Factores que Determinan la Esperanza de Vida

La esperanza de vida de la colonia es un **valor calculado dinámicamente** en función de múltiples variables:

| Factor | Dirección | Cómo afecta |
|---|---|---|
| **Parámetros ecológicos del entorno** (contaminación residual) | ↑ mejora al reforestar | La contaminación ambiental del mundo antiguo es el mayor lastre inicial |
| **Calidad nutricional media de la colonia** | ↑ con variedad y suficiencia | Déficits crónicos → enfermedades crónicas → menor LE |
| **Infraestructura médica** | ↑ con enfermería/hospital | Sin médico, las lesiones y enfermedades graves matan donde antes no lo harían |
| **Higiene de la colonia** | ↑ con letrinas, agua limpia | La enfermedad fecal-oral es prevenible pero mata mucho si no se gestiona |
| **Ánimo medio de la colonia** | ↑ con buenas condiciones | El estrés crónico y la miseria reducen la esperanza de vida |
| **Exposición a carbón y contaminación industrial** | ↓ con industria pesada | El progreso tecnológico introduce nuevas causas de muerte |
| **Hacinamiento** | ↓ con superpoblación sin infraestructura | Propagación acelerada de enfermedades infecciosas |

### Rango de Juego

| Fase | Esperanza de Vida Típica | Condición necesaria |
|---|---|---|
| Inicio | ~50–55 años | Estado base |
| Early-mid game | ~60 años | Letrina, agua limpia, enfermería básica |
| Mid game | ~65–70 años | Hospital, médico competente, nutrición variada, algo de reforestación |
| Late game | ~75–80 años | Ecología recuperada, industria limpia, sistema médico desarrollado |

> Superar los 80 años debería requerir condiciones excepcionales en todos los factores simultáneamente.

### Ciclo de Vida Individual

Cada colono tiene **edad** (visible en su panel) y sigue este ciclo:

```
Nacimiento (0)
  → Infancia (0–13): dependiente, no trabaja, consume recursos
  → Adolescente (14–16): trabaja en tareas ligeras con penalización
  → Adulto (17–45): plena capacidad, atributos físicos en desarrollo
  → Madurez (46–55): declive lento de atributos físicos; mentales siguen
  → Vejez (56+): atributos físicos reducidos significativamente
  → Muerte natural (probabilística, aumenta con la edad)
```

La **probabilidad de muerte natural** aumenta a partir de los 45 años de forma gradual. No hay un límite fijo — un colono puede morir a los 52 o sobrevivir hasta los 70+ dependiendo de su Salud individual y las condiciones de la colonia.

### Visibilidad para el Jugador

La **esperanza de vida** aparece en el panel demográfico de la colonia como un valor calculado, junto con:
- Edad media actual de la colonia
- Número de nacimientos este año / año pasado
- Número de muertes este año (desglose: enfermedad / accidente / vejez)
- Tasa de reemplazo (¿crece o decrece la población?)

Esto permite al jugador ver con claridad si su colonia está en declive demográfico o en crecimiento.

### Nacimientos

Los colonos adultos emparejados pueden tener hijos. La tasa de nacimiento depende de:
- **Ánimo de la pareja** — parejas felices tienen más hijos
- **Nutrición** — déficits graves reducen la fertilidad
- **Espacio disponible** — hacinamiento extremo inhibe los nacimientos
- **Edad de la pareja** — fertilidad reducida pasados los 40

Los hijos nacen como colonos con atributos heredados de sus padres. Crecen en tiempo real dentro del juego: no son instantáneos. Una colonia que pierde muchos adultos y no cuida a sus jóvenes puede colapsar demográficamente.

### Dinámicas Generacionales

El sistema de herencia de atributos (ver `colonist-attributes.md`) crea dinámicas generacionales visibles:
- Una colonia que ha priorizado la agricultura durante 30 años de juego produce colonos con mayor Conocimiento Natural de media.
- Un colono con Salud alta que sobrevive hasta viejos y tiene muchos hijos mejora el pool genético de la colonia.
- La pérdida de un anciano con mucho conocimiento (medicina, artesanía) es costosa si no se ha transmitido ese saber.

---
