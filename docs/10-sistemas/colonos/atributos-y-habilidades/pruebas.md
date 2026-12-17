---
titulo: Pruebas — Atributos y habilidades
sistema: colonos/atributos-y-habilidades
estado: borrador
fecha: 2026-12-17
relacionados: [./especificacion.md]
---

# Pruebas — Atributos y habilidades

Reescritas con la especificación del 2026-12-17 (cuatro atributos, niveles y técnicas). Los criterios anteriores (CA-01 a CA-75) quedan retirados y están en el historial de git; la numeración nueva empieza en CA-101 para que ningún ID cambie de significado.

Con los valores propuestos en «Parámetros», salvo que el criterio diga otros. «Arnés»: test que evalúa las fórmulas directamente, con horas, nacimientos y muertes inyectados.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo |
|----|---|---|---|
| CA-101 | GIVEN los `data/` propuestos WHEN se crea un colono THEN tiene exactamente Cuerpo, Manos, Cabeza y Salud y una habilidad por cada categoría del MVP, incluida Organización | Reglas 1 y 8 | automático |
| CA-102 | GIVEN Cuerpo con innato 70 WHEN se lee a los 30, 46, 50, 60, 76 y 90 años THEN da 70; 70; 67,2; 54,6; 21; 21 (± 1e-6) | Regla 6, F1 | automático |
| CA-103 | GIVEN los cuatro atributos con innato 70 WHEN se leen a los 90 años THEN Manos y Cabeza dan 70, y Cuerpo y Salud, 21 | Regla 6 | automático |
| CA-104 | GIVEN Salud con innato 1 WHEN se lee a los 90 años THEN da 1 | F1 (clamp) | automático |
| CA-105 | GIVEN un colono que trabaja diez años a jornada completa en cualquier puesto WHEN se cierra el último día THEN sus cuatro innatos son idénticos bit a bit a los del principio | Reglas 3 y 5 | automático |
| CA-106 | GIVEN madre 70, padre 50, `w` = 0,6 inyectado y ruido 0 WHEN nace un hijo THEN su innato es 62 ± 1e-6 | Regla 7, F3 | automático |
| CA-107 | GIVEN 10.000 nacimientos con la semilla fija WHEN se sortea `w` THEN todos están en [0,3; 0,7] y la correlación entre los pesos de dos atributos distintos del mismo hijo está entre −0,05 y 0,05 | F3 (peso por atributo) | automático |
| CA-108 | GIVEN la misma semilla y los mismos padres WHEN se repite el nacimiento THEN los innatos son idénticos bit a bit | F3 (determinismo) | automático |
| CA-109 | GIVEN dos padres con habilidad 95 en todo e innatos 50, ruido 0 WHEN nace un hijo THEN sus innatos son 50 y sus habilidades 0 | Reglas 4 y 7 (no se hereda lo practicado) | automático |
| CA-110 | GIVEN dos padres de 80 años con Cuerpo de innato 60, ruido 0 WHEN nace un hijo THEN su Cuerpo innato es 60 | Regla 7 (el declive no se hereda) | automático |
| CA-111 | GIVEN 25,0 años, principal 50, Cabeza 50, habilidad 0 y 8 h WHEN se cierra el día THEN la habilidad sube 0,1458333 ± 1e-6 | Regla 9, F4 | automático |
| CA-112 | GIVEN principal y Cabeza en 50 WHEN se simulan a jornada completa los tramos [16, 46), [30, 45), [40, 50) y [30, 60) THEN la habilidad es 89,7, 61,2, 38,5 y 76,7 (± 0,3) | F4 (calibración) | automático |
| CA-113 | GIVEN una habilidad de 80 WHEN pasan 5 años sin horas en su categoría THEN vale 75 ± 0,01 | Regla 10, F5 | automático |
| CA-114 | GIVEN habilidades de 6, 5 y 3 sin práctica WHEN pasan 3 años THEN valen 5, 5 y 3 | F5 (suelo) | automático |
| CA-115 | GIVEN 6 h trabajadas con `dias_por_estacion` 15 WHEN se calcula F6 THEN da 4,565625 (exacto) | F6 | automático |
| CA-116 | GIVEN el primer día con inicio a las 6:00, 8 h en una categoría y ninguna en otra WHEN se cierra THEN la práctica es de 6,0875 días y el desuso de la otra usa 4,565625 | Caso 16 | automático |
| CA-117 | GIVEN 4 h en un puesto de Madera con principal Cuerpo 50 y 4 h en otro de Madera con principal Manos 70, Cabeza 50, 25,0 años, habilidad 0 WHEN se cierra el día THEN Madera vale 0,175 ± 1e-6, también con las entradas en orden inverso | Regla 12, caso 6 | automático |
| CA-118 | GIVEN un colono inicial de 40 años, Cuerpo 60, Cabeza 50 y un oficio de Madera WHEN se generan sus habilidades THEN Madera vale 69,2 ± 0,5; con dos oficios, 44,5 ± 0,5 en cada uno; con 16 años o menos, ninguno | Regla 13, F7 | automático |
| CA-119 | GIVEN la semilla fija WHEN se generan 10.000 innatos con F8 THEN la media es 50 ± 0,5 y la desviación 15 ± 0,5 | F8 | automático |
| CA-120 | GIVEN habilidades de 39,99, 40, 74,99 y 75 WHEN se lee su nivel THEN son aprendiz, oficial, oficial y maestro | Regla 14 | automático |
| CA-121 | GIVEN una técnica de Piedra que exige maestro y ningún vivo con Piedra ≥ 75 WHEN se consulta THEN está Dormida; cuando un vivo llega a 75, Ejercible | Regla 15 | automático |
| CA-122 | GIVEN una técnica Ejercible con un solo vivo con el nivel WHEN se aplica su muerte THEN está Dormida en ese mismo paso | Caso 14 | automático |
| CA-123 | GIVEN una técnica de maestro Ejercible con un solo vivo en 75,001 y margen 3 WHEN baja por desuso a 74 THEN sigue Ejercible; al bajar de 72, Dormida; si sube a 74,9, sigue Dormida; al llegar a 75, Ejercible | Caso 15, regla 15 (margen) | automático |
| CA-124 | GIVEN una técnica de Piedra WHEN hay 2 vivos con el nivel THEN está Ejercible; con 3, Afianzada; si los tres mueren, Dormida | Regla 15 | automático |
| CA-125 | GIVEN un Fallecido con Piedra 99 y ningún vivo con el nivel WHEN se consulta una técnica de Piedra THEN está Dormida | Regla 15 | automático |
| CA-126 | GIVEN una partida guardada con técnicas en distintos estados WHEN se carga THEN los estados son los mismos, y el guardado no contiene ninguna relación colono–técnica ni ningún nivel | Reglas 14 y 15 | automático |
| CA-133 | GIVEN 25,0 años, principal 50, Cabeza 50, habilidad 0 y 8 h trabajadas junto a un maestro de la categoría WHEN se cierra el día THEN la habilidad sube 0,21875 ± 1e-6 (1,5 veces la de CA-111) | F4 (`factor_maestro`) | automático |
| CA-134 | GIVEN 1.000 semillas WHEN se generan los fundadores THEN en todas hay al menos uno con Piedra ≥ 80 | Regla 13 (maestro garantizado) | automático |
| CA-127 | GIVEN `data/` con un puesto que tiene la Salud de principal, o Cuerpo de principal y de secundario WHEN arranca la validación THEN se rechaza nombrando el puesto y el atributo | Caso 5 | automático |
| CA-128 | GIVEN, uno por uno, `habilidad_oficial` ≥ `habilidad_maestro`; `peso_herencia_min` > `peso_herencia_max`; una técnica con una categoría que no existe; cada parámetro fuera de su rango WHEN arranca la validación THEN se rechaza con un mensaje que nombra el dato | Parámetros | automático |
| CA-129 | GIVEN la misma semilla y el mismo registro de órdenes WHEN se simulan 50 años con nacimientos, trabajo y muertes THEN el hash de atributos, habilidades y técnicas es idéntico entre dos ejecuciones y entre velocidades | Determinismo | soak |
| CA-130 | GIVEN una partida y un mod que añade un atributo WHEN se carga dos veces THEN cada vivo tiene el atributo nuevo con el mismo innato en las dos cargas | Caso 19 | automático |
| CA-131 | GIVEN un colono de 60 años con Cuerpo innato 70, Madera 80 practicando y Piedra 40 sin practicar desde hace 3 días WHEN se abre su panel THEN se ven los cuatro atributos, «70 innato, −16 por la edad» en Cuerpo, Madera «maestro · Practicando» y Piedra «oficial · Sin practicar desde hace 3 días», sin que ningún dato dependa solo del color | Requisitos de interfaz | captura |
| CA-132 | GIVEN una técnica de Agricultura con una sola persona con el nivel, Marta WHEN se abre la consulta de técnicas THEN pone que solo la sabe Marta, y no aparece ningún aviso emergente; cuando Marta muere, la técnica se muestra Dormida | Requisitos de interfaz | captura |
