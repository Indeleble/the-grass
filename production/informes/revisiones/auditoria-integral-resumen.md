---
titulo: Auditoría integral 2027-01-01, resumen
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/informes/revisiones/auditoria-integral-detalle.md
  - production/informes/revisiones/auditoria-integral-plan.md
---
# Auditoría integral: resumen

Para el usuario. Las pruebas de cada cosa están en el [detalle](auditoria-integral-detalle.md) y lo que propongo hacer, en el [plan](auditoria-integral-plan.md).

## En una frase
La forma de trabajar es buena y el código está cuidado, pero **falta una copia de seguridad**, y varios frenos se pueden pasar sin querer.

## Recomendación
**Seguir, pero cerrar antes cuatro cosas pequeñas:**
1. **Subir el trabajo a GitHub.** Hay 7.728 commits, todo desde el 9 de diciembre, solo en este PC.
2. **Que la revisión valga para un código concreto.** Hoy, si el código cambia después de aprobarse, el script lo integra igual.
3. **Compilar y probar después de juntar ramas.** Hoy se hace de vez en cuando; entre las dos últimas pruebas completas se juntaron 58 ramas.
4. **Arreglar las carpetas de sesión sobrantes.** Hay 21, y reutilizar uno de esos nombres puede hacer que una sesión trabaje directamente sobre `main`.

La primera necesita tu permiso. Las otras tres caben en una sesión corta de herramientas.

## Lo que está bien
- **Test antes que código:** se cumple de verdad en casi todas las historias.
- **Revisión independiente:** encuentra algo en 9 de cada 10 ramas, también fallos serios que los tests no veían.
- **Reparto:** dos sesiones no pueden reservar los mismos archivos; lo he probado.
- **Separación entre simulación y dibujo:** se respeta, y hay tests que lo vigilan.
- **Rastro:** se sabe qué sesión hizo cada cambio, casi siempre con qué modelo, y por qué.
- **Hoy:** la última batería completa pasó, con 17.502 tests en verde.

## Problemas principales

| Gravedad | Problema | Qué significa |
|---|---|---|
| **Crítico** | Sin copia fuera del PC (AI-01) | Si falla el disco, se pierden tres semanas de trabajo |
| Alto | La aprobación no está atada al código (AI-02) | No consta que haya pasado, pero nada lo impide |
| Alto | No se prueba lo ya juntado (AI-03) | Un fallo puede pasar días escondido entre decenas de ramas |
| Alto | La prueba larga está caducada (AI-04) | No detectaría una regresión, y nunca construye zanjas, muros ni acequias |
| Alto | El juego no guarda ni carga (AI-07) | Las piezas existen, sin conectar. Cuanto más tarde, más fallos juntos |
| Alto | El agua honda congela la imagen (AI-08) | Más de un segundo en tu PC; en uno peor quizá se cierre el juego. Ya hay historia: hidrología 046b |

Hay 13 medios y 7 menores o informativos en el detalle.

**Una aclaración.** El encargo habla de un mapa de 40 km y miles de colonos. Lo aprobado es 4 km, hasta 8 más adelante, y 500 colonos. Para 40 km haría falta otra arquitectura. Si es lo que quieres, hay que decidirlo aparte.

## Las diez preguntas

1. **¿Puedo confiar en que el entorno ejecuta bien las tareas?**
   Sí, en tareas pequeñas y revisadas. No te fíes todavía de lo que pasa después de juntar ramas.

2. **¿Y en que los agentes respetan la arquitectura?**
   En lo que vigila un test, sí: simulación sin Godot, azar y órdenes. En lo que solo está escrito, no del todo: hay 21 carpetas que dependen unas de otras en círculo. Ya decidiste la medida.

3. **¿Detecto cuándo entra deuda?**
   En parte. Se anota mucho y bien, pero nadie ve si un test se afloja, y 28 deudas esperan repaso.

4. **¿Recupero el estado tras un fallo?**
   De una sesión cortada, sí, a mano. De un fallo del disco, no.

5. **¿Puedo hacer crecer el juego sin que cada vez cueste más?**
   Todavía no. Las herramientas copiadas y las carpetas en círculo lo encarecen. Las medidas 2 y 3 van justo a eso.

6. **¿Detecto regresiones antes de integrar?**
   Las de cada rama, casi todas. Las que nacen al juntar dos ramas, después. Las de partidas largas, hoy no.

7. **¿Controlo las decisiones de arquitectura?**
   Sí: los documentos aprobados están protegidos y no hay historias con ADR sin aprobar. Los puntos débiles son la consola, que se salta esa protección, y los cambios de la principal en sus propias herramientas.

8. **¿Sé qué hizo cada agente y por qué?**
   Sí. Solo faltan las instrucciones que recibió cada sesión, que no se guardan. El gasto está mal medido.

9. **¿Puedo aumentar el número de agentes sin perder fiabilidad?**
   No ahora. Limitan la memoria del PC y lo que tú puedes revisar: hay 57 historias sin cerrar y el tope es 20.

10. **¿Está el proyecto preparado para seguir creciendo así?**
    Con condiciones. La base aguanta; antes hacen falta las cuatro cosas de arriba, y pronto el guardado, el agua repartida y una prueba larga útil.

## Qué decidir
1. ¿Subo `main` a GitHub, tras comprobar que el repositorio es privado? **Recomendado: sí, hoy.**
2. ¿Autorizas una sesión de herramientas para los puntos 2, 3 y 4? **Recomendado: sí.**
3. ¿Adelantamos el guardado a los sistemas nuevos? **Recomendado: sí, después del agua 046b.**
4. ¿Renovamos la prueba larga cuando se integren los arreglos de acequias? **Recomendado: sí.**

## Hasta dónde llega esta auditoría
No se ha compilado, ni pasado tests, ni abierto el juego, porque había otras sesiones trabajando. He probado los frenos en un repositorio aparte y leído el código por muestras. Lo que es sospecha está marcado como tal en el detalle.
