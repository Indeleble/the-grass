---
titulo: Paso 2, los números del primer y segundo año (V4)
sistema: investigacion
estado: borrador
fecha: 2026-12-30
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/hoja-de-ruta-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/paso-2-comida-que-se-estropea.md
  - docs/30-investigacion/auditoria-de-diseno/paso-2-nopal.md
  - docs/10-sistemas/produccion/recoleccion/especificacion.md
  - docs/10-sistemas/agricultura/cultivos/especificacion.md
  - docs/10-sistemas/construccion/edificios/especificacion.md
  - docs/10-sistemas/partida/inicio-y-fin/especificacion.md
---
# Los números del primer y segundo año

Cuentas sobre papel con las propuestas de `paso-2-comida-que-se-estropea.md` y `paso-2-nopal.md` aplicadas. No salen del juego: ese contraste llegará cuando existan plantas y colonos.

## Qué sale
1. **La comida funciona.** Hay tres maneras de llegar vivos al tercer año, y son distintas.
2. **Acopiar sin medida ya cuesta.** Se pierden más de 2.000 kg al año si todo queda al aire libre.
3. **La madera no sobra,** siempre que se queme. El soto inicial aguanta los dos años y después queda casi justo.
4. **Falla la mano de obra.** Sobrevivir ocupa entre el 11 % y el 21 % del tiempo de trabajo. La hoja de ruta pide que ningún plan deje a la mitad de la gente sin nada que hacer, y **eso no se cumple** solo con comer y calentarse.

## De qué se parte

| Dato | Valor | Fuente |
|---|---|---|
| Personas | 12 adultos, sin nacimientos en dos años | `partida/inicio-y-fin`, regla 8; sin nacimientos [supuesto] |
| Año | 60 días de juego; un día son 6,0875 naturales (k) | `partida/tiempo` |
| Consumo | 109,6 kg al día; 6.574,5 kg al año | `produccion/recoleccion`, F4 |
| Comida inicial | 3.287 kg de grano | `partida/inicio-y-fin`, regla 7 |
| Mijo | Da 0,10 kg/m² y gasta 0,01 de semilla; siembra, días 1-5; cosecha, días 18-22 | `agricultura/cultivos`, F8 y regla 18 |
| Tuna | 6 kg por planta, días 16-30 de cada año | `ecologia/vegetacion`, regla 28 |
| Nopalera de arranque | 1.200 plantas (aprobadas: 974) | `paso-2-nopal.md` |
| Pérdidas y secado | Tablas de C1 | `paso-2-comida-que-se-estropea.md` |
| Trabajo disponible | 12 × 8 h × 60 días = 5.760 h al año | 8 h de jornada: `colonos/trabajo`; [cálculo] |
| Distancias y carga | 200 m a la pila, 25 kg por viaje (× k) | 200 m [supuesto]; carga: `produccion/recoleccion`, Parámetros |

Las horas son de reloj en el sitio: horas de referencia divididas entre k. No hay heladas, el campo tiene agua suficiente y todos trabajan con eficacia 1 [supuesto].

## Comida: tres planes que llegan
Todo [cálculo], día a día.

| | **Fruta** | **Mixto** | **Campo** |
|---|---|---|---|
| Mijo, año 1 | Nada | 2 ha | 8,05 ha |
| Mijo, año 2 | 2 ha | 2 ha | 8,05 ha |
| Tuna recogida al año | 7.200 kg | 7.200 kg | Nada |
| De ella, para secar | 5.556 kg | 5.556 kg | Nada |
| Despensa lista | Antes del día 25 | Hacia el día 40 | Hacia el día 40 |
| Se estropea, años 1 / 2 | 694 / 582 kg | 1.366 / 642 kg | 575 / 269 kg |
| Peor momento: queda el día 75 | 244 kg (2 días) | 1.361 kg (12 días) | 912 kg (8 días) |
| Queda al acabar el año 2 | 2.840 kg | 3.910 kg | 3.792 kg |
| Su riesgo | Todo depende de la despensa y del secado | Pide campo y cosecha a la vez | Siembra y cosecha ocupan a casi todos; una helada en flor quita la mitad (cultivos, F8) |

Los kilos son equivalentes en grano. Lo estropeado no incluye la quinta parte que se pierde al secar. El día 76 llega la fruta del segundo verano.

**Lo que pasa si algo cambia**

| Caso | Resultado |
|---|---|
| Hoy, 974 nopales, sin pérdidas ni campo | Hambre hacia el día 191 (coincide con recolección, F4) |
| 1.200 nopales sin secar ni sembrar | Hambre el día 44 |
| 974 nopales, secando, despensa el día 20, sin campo | Hambre el día 71 |
| 1.200 nopales, secando, sin despensa ni campo | Hambre el día 72 |
| 1.200 nopales, secando, despensa el día 20, sin campo | Hambre el día 130 |
| Plan Fruta con la despensa el día 30 | Hambre el día 75, uno antes de la fruta |
| Plan Mixto sin despensa | Hambre el día 375; con 2,5 ha, no la hay |

«Hambre» es el primer día sin ración completa, no la muerte: quedan unos 10 días para reaccionar (`colonos/necesidades`). **Aviso:** el plan Fruta va muy justo. Es viable para quien construye pronto la despensa, no para quien se despista.

**¿Compensa guardarlo todo?** Con 8,05 ha y toda la fruta:

| Se estropea | Año 1 | Año 2 |
|---|---|---|
| Hoy | 0 | 0 |
| Al aire libre | 2.249 kg | 2.968 kg |
| Con despensa desde el día 40 | 1.748 kg | 1.128 kg |

## Madera y leña

| Partida | Año 1 | Año 2 | Fuente |
|---|---|---|---|
| Leña para el frío | 32,3 m³ | 28,8 m³ | `produccion/recoleccion`, F5, caso de −2 °C; el año 1 pasa la primavera al raso |
| Leña inicial | 6,09 m³ | — | `partida/inicio-y-fin`, regla 7 |
| Madera para construir | 8,72 m³ | — | Coeficientes de `construccion/edificios` |
| Chopos que hay que talar | 60 | 50 | [cálculo], 0,4 m³ de madera y 0,2 de leña por chopo (`ecologia/vegetacion`, F11) |

La construcción del año 1 son tres viviendas, dos casetas, una despensa y un aserradero [supuesto].

- **Hay que trocear madera para calentarse.** Si solo se quema la leña de la tala, el año 1 pide unas 131 talas y sobra madera. Troceando, 60.
- **Quedan en pie 103 de los 213 chopos** al acabar el año 2.
- **Después, casi equilibrio.** Las 213 cepas dan unos 27,2 m³ al año y se queman 28,8. Faltan 1,6 m³: hay que plantar, abrigar las casas o acercarse a otro soto. En mal suelo, faltaría bastante más.

La hoja de ruta (M4) pide que la madera no sobre: **se cumple.** Que la masa quemada cuadre no se ha comprobado aquí.

## Mano de obra
Horas de reloj al año, para las 12 personas juntas [cálculo].

| Tarea | Fruta, año 1 | Fruta, año 2 | Mixto, año 1 | Mixto, año 2 | Campo, año 1 | Campo, año 2 |
|---|---|---|---|---|---|---|
| Sembrar | 0 | 115 | 115 | 115 | 463 | 463 |
| Cosechar mijo | 0 | 100 | 100 | 100 | 402 | 402 |
| Recoger fruta | 301 | 301 | 301 | 301 | 0 | 0 |
| Secar | 91 | 91 | 91 | 91 | 0 | 0 |
| Talar, acarrear y trocear | 40 | 40 | 40 | 40 | 40 | 40 |
| Construir | 333 | 0 | 333 | 0 | 333 | 0 |
| **Total** | **765** | **647** | **980** | **647** | **1.238** | **905** |
| **Del tiempo disponible** | **13 %** | **11 %** | **17 %** | **11 %** | **21 %** | **16 %** |

Construir incluye extraer y acarrear piedra y tierra, con 12 h por m³ de piedra [supuesto].

**Dos lecturas a la vez:**
- **En los picos falta gente.** En el plan Campo, sembrar ocupa unas 93 de las 96 horas diarias durante cinco días, y cosechar, unas 80. Quien elige ese plan no puede hacer nada más esas semanas.
- **El resto del año sobran manos:** entre 4.500 y 5.100 horas.

**Qué hacer con ellas.** La recomendación es no inventar tareas ni alargar las que hay. Esas horas son lo que permite trabajar en el valle: acequias, terrazas, caminos y construir bonito, que es donde está el interés (`paso-2-arco-de-la-partida.md`). Cocinar, moler, llevar agua y cuidar herramientas ocuparán una parte cuando existan.

**Con una alarma:** una zanja de 207 m³ cuesta unas 68 horas (`mundo/terraformacion`, F3). Con 4.500 horas libres se harían unas 66 al año. Puede ser demasiado para una obra que la visión quiere lenta y costosa. Habría que mirarlo al probar la terraformación con colonos.

## Aceptación

| Lo que pide la hoja de ruta | ¿Se cumple sobre el papel? |
|---|---|
| Guardar todo deja de ser siempre lo mejor (C1) | Sí |
| Ningún alimento cubre el año con menos de la mitad de terreno y trabajo que los demás (C2) | Sí frente al mijo, justo en terreno; no frente a la lenteja sola |
| Al menos dos planes viables distintos (V4) | Sí: Mixto y Campo con margen, Fruta muy justo |
| Ningún plan deja a la mitad de la gente sin nada que hacer (V4) | **No con sobrevivir solo.** Depende de las obras del valle |
| La madera no sobra (M4) | Sí |

## Lo que podría cambiar las cuentas
- **El rendimiento del mijo.** El factor 0,667 de cultivos está sin verificar. Si es menor, crece el campo.
- **Las heladas y la sequía.** No están en ningún plan.
- **El secado.** La pérdida, el trabajo y la vida media de la tuna seca son supuestos.
- **Las distancias.** Con el soto o la nopalera a más de 200 m, sube el acarreo.
- **El ritmo del secado.** Casi toda la fruta se seca en ocho días; no se ha contado cuánto secadero hace falta.

## Preguntas abiertas
Por orden de importancia.
1. `[PREGUNTA]` ¿Las manos libres son para las obras del valle y para construir bonito? **Recomendada: sí,** sin hacer más pesada la supervivencia. La alternativa es encarecer la comida y la leña hasta ocupar a media colonia, que daría un arranque más duro y más repetitivo.
2. `[PREGUNTA]` ¿Aceptamos que calentarse obligue a trocear madera y que el soto inicial quede casi justo desde el año 3? **Recomendada: sí.** Empuja a plantar árboles y a abrigar las casas. La alternativa es un soto inicial mayor.
