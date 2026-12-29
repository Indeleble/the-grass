# Suavizado 011: la escena de prueba del cruce

Escena `src/Game/Terrain/Trial/DugTrial.tscn`, 1600×900, 2026-12-29, con la regla de la 011.

**Las capturas no cambian:** `bottoms` y `bottoms-reversed` son iguales byte a byte que las de `../suavizado-del-terreno-006/`, y el campo de la escena tiene el mismo hash con la regla y sin ella. Con zanjas de 2 m sobre una de 4 m no se da el caso que arregla la 011 (lo cubren los tests de `DugFieldCrossingTests`).

El escalón que se ve en el cruce tiene otra causa: `DugFieldTile.Offer` une dos formas por «dentro / borde más cercano» y no por la que deja el suelo más bajo. Medido alrededor de los dos cruces: 28 y 24 muestras demasiado altas (hasta 0,76 y 0,69 m); con la unión por altura mínima (prueba temporal, no guardada), 0 y 0. Ver «Pendiente» en la ficha 011.

El resto de capturas salen de la misma tanda y son redundantes: se pueden borrar.
