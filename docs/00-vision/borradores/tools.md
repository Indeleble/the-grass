
> **Nota de actualización (2026-11-21).** Borrador de entrada. Donde choca con `docs/00-vision/descripcion-del-juego.md`, manda la descripción. El destino de cada sección está en `docs/10-sistemas/trazabilidad-borradores.md`. En este archivo:
> - Las ruinas dan, de vez en cuando, alguna herramienta, nunca tecnología que funcione (D20). Las especificaciones de `progresion/ruinas` y `produccion/herramientas` deciden si una herramienta de nivel 5 o superior de las ruinas encaja con esa regla.
> - Las expediciones se aplazan (D22).
> - `building-system.md` nunca existió: el almacén de herramientas lo define `construccion/edificios`.
> - La fórmula de eficiencia de zona se unifica en `colonos/trabajo` (C13).

## Concepto Central

Las herramientas son el puente entre los colonos y el trabajo. Sin herramienta adecuada, casi cualquier tarea es posible pero extremadamente lenta. Con la herramienta correcta y de buena calidad, los colonos multiplican su productividad.

Dos ejes definen la calidad de una herramienta:
- **Material** — de qué está hecha (piedra, hierro, acero...). Define el techo de rendimiento.
- **Diseño** — qué tan bien está fabricada (básico, mejorado, refinado). Desbloqueado por tecnología. Extrae el máximo del material.

Una hacha de hierro con diseño refinado rinde notablemente mejor que una hacha de hierro con diseño básico.

---

## Ciclo de Vida de una Herramienta

```
FABRICACIÓN → USO → DESGASTE → REPARACIÓN (x2 máx.) → ROTURA DEFINITIVA
```

1. Se fabrica en un puesto artesanal (primitivo o edificio).
2. Se almacena en el almacén de herramientas de la zona que la usa.
3. Los trabajadores la recogen al inicio de la jornada y la devuelven al terminar.
4. Con el uso, la durabilidad baja gradualmente.
5. Cuando la durabilidad cae por debajo de cierto umbral, se puede **reparar**.
6. Máximo **2 reparaciones** por herramienta. Cada reparación es más cara que la anterior.
7. Tras la segunda rotura, la herramienta se destruye y hay que fabricar una nueva.

### Durabilidad y reparación
```
Nueva:          ████████████  100%
Reparable (1ª): ██████░░░░░░   50%  → coste: materiales base × 0.3
Reparable (2ª): ███░░░░░░░░░   25%  → coste: materiales base × 0.5
Rota:           ░░░░░░░░░░░░    0%  → destruida, necesita reemplazo
```

La velocidad de desgaste depende de:
- **Intensidad de uso** — uso continuo desgasta más rápido que uso esporádico.
- **Material de la herramienta** — las herramientas de piedra se rompen mucho antes que las de hierro.
- **Adecuación al trabajo** — usar una herramienta para un trabajo para el que no está diseñada la desgasta más rápido.

---

## Propiedad y Almacenamiento

Las herramientas son **compartidas** dentro de la zona — no pertenecen a un colono específico.

- Cada zona con trabajo físico tiene un **almacén de herramientas** (asset externo del edificio, ver `docs/10-sistemas/construccion/edificios`).
- Al inicio de la jornada, cada trabajador activo recoge una herramienta del almacén.
- Al terminar la jornada (o al pausar por necesidades), la devuelve.
- Si no hay herramienta disponible en el almacén local, el colono puede:
  1. Ir al **almacén global** de la colonia a buscar una (pierde tiempo de traslado).
  2. Trabajar **sin herramienta** con penalización severa de velocidad.

### Sin herramienta disponible
| Situación | Multiplicador de velocidad |
|---|---|
| Herramienta correcta y en buen estado | ×1.0 (base) |
| Herramienta correcta pero deteriorada (<25%) | ×0.7 |
| Sin herramienta, trabaja con las manos/improvisa | ×0.15 |
| Asset primitivo (sin edificio, piedra/palo) | ×0.25 |

---

## Especialización: Una Herramienta por Tarea

Las herramientas están muy especializadas. Usar la herramienta incorrecta para una tarea es posible pero ineficiente y desgasta ambos (herramienta y colono) más rápido.

### Categorías y herramientas por trabajo

#### Madera
| Herramienta | Trabajo específico | Atributo relevante |
|---|---|---|
| **Hacha de leñador** | Tala de árboles | Fuerza |
| **Hacha de mano** | Carpintería general, desbastar | Destreza |
| **Sierra de troncos** | Cortar troncos en tablas gruesas | Fuerza |
| **Sierra fina** | Cortar tablas en piezas precisas | Destreza |
| **Formón + mazo** | Talla fina, ensamblajes de madera | Destreza |
| **Cepillo** | Acabado y alisado de madera | Destreza |

#### Piedra y minería
| Herramienta | Trabajo específico | Atributo relevante |
|---|---|---|
| **Pico de minero** | Extracción de piedra y mineral | Fuerza |
| **Cuña + mazo** | Partir bloques grandes de roca | Fuerza |
| **Cincel** | Talla y acabado de piedra | Destreza |

#### Agricultura
| Herramienta | Trabajo específico | Atributo relevante |
|---|---|---|
| **Azada** | Preparar el suelo, remover tierra | Fuerza |
| **Pala** | Cavar, mover tierra y compost | Fuerza |
| **Hoz** | Cosechar cereales y herbáceas | Destreza |
| **Rastrillo** | Nivelar suelo, recoger residuos | Resistencia |
| **Plantador** | Plantar semillas y plántulas con precisión | Destreza + Conocimiento Natural |

#### Ganadería
| Herramienta | Trabajo específico | Atributo relevante |
|---|---|---|
| **Cuchillo de carnicero** | Sacrificio y procesado de animales | Destreza |
| **Tijeras de esquilar** | Obtener lana | Destreza + Empatía |
| **Cubo y útiles de ordeño** | Obtener leche | Empatía |

#### Construcción
| Herramienta | Trabajo específico | Atributo relevante |
|---|---|---|
| **Martillo** | Clavar, construir estructuras de madera | Fuerza + Destreza |
| **Paleta de albañil** | Trabajar mortero, adobe, ladrillo | Destreza |
| **Nivel** | Asegurar horizontalidad en construcción | Inteligencia + Destreza |
| **Trépano / barrena** | Perforar madera | Destreza |

#### Artesanía y manufactura
| Herramienta | Trabajo específico | Atributo relevante |
|---|---|---|
| **Cuchillo de artesano** | Talla, preparación de materiales | Destreza |
| **Aguja y punzón** | Costura, trabajo con cuero y tela | Destreza |
| **Alicates y tenazas** | Trabajo con metal caliente | Destreza + Fuerza |
| **Lima** | Acabado de piezas metálicas | Destreza |

#### Caza y exploración
| Herramienta | Trabajo específico | Atributo relevante |
|---|---|---|
| **Arco y flechas** | Caza | Destreza + Velocidad |
| **Lanza** | Caza mayor, defensa | Fuerza + Velocidad |
| **Cuchillo de caza** | Despiece, supervivencia | Destreza |
| **Trampas** | Caza pasiva | Destreza + Conocimiento Natural |

#### Medicina
| Herramienta | Trabajo específico | Atributo relevante |
|---|---|---|
| **Kit de herboristería** | Recolectar y procesar plantas medicinales | Conocimiento Natural |
| **Instrumental médico básico** | Curas, cirugía primitiva | Destreza + Empatía |

---

## Evolución Tecnológica: Material × Diseño

La calidad final de una herramienta resulta de combinar su **tier de material** con su **tier de diseño**.

### Tiers de material
| Tier | Material | Disponibilidad | Multiplicador base |
|---|---|---|---|
| 1 | Piedra / sílex | Inicio (sin tecnología) | ×0.35 |
| 2 | Madera endurecida / hueso / asta | Neolítico básico | ×0.50 |
| 3 | Hierro | Metalurgia básica | ×1.00 |
| 4 | Hierro templado | Metalurgia media | ×1.20 |
| 5 | Acero | Metalurgia avanzada | ×1.50 |

### Tiers de diseño (desbloqueados por árbol tecnológico)
| Tier | Descripción | Modificador |
|---|---|---|
| **Básico** | Funcional pero ineficiente. Sin conocimiento técnico. | ×0.8 |
| **Mejorado** | Mejor ergonomía, filo más duradero, peso equilibrado. | ×1.0 |
| **Refinado** | Diseño óptimo para la tarea. Requiere artesano con Destreza alta. | ×1.25 |

### Calidad total
```
Calidad = Multiplicador_material × Multiplicador_diseño
```

**Ejemplos:**
| Herramienta | Material | Diseño | Calidad final |
|---|---|---|---|
| Hacha de piedra, básica | ×0.35 | ×0.8 | **×0.28** |
| Hacha de hierro, básica | ×1.00 | ×0.8 | **×0.80** |
| Hacha de hierro, mejorada | ×1.00 | ×1.0 | **×1.00** |
| Hacha de hierro, refinada | ×1.00 | ×1.25 | **×1.25** |
| Hacha de acero, refinada | ×1.50 | ×1.25 | **×1.875** |

---

## Fabricación de Herramientas

Las herramientas se fabrican en puestos artesanales. El nivel del puesto limita qué tier de herramienta se puede fabricar.

### Puestos de fabricación y capacidades

| Puesto | Tier máximo fabricable | Tier diseño máx. | Velocidad |
|---|---|---|---|
| **Asset primitivo** (tronco + piedra de afilar) | Tier 2 (madera/hueso) | Básico | Muy lenta |
| **Taller de artesano básico** | Tier 2 | Mejorado | Normal |
| **Fragua pequeña** | Tier 3 (hierro) | Básico | Normal |
| **Fragua con yunque** | Tier 3–4 | Mejorado | Normal |
| **Taller metalúrgico avanzado** | Tier 4–5 | Refinado | Rápida |

### Materiales necesarios (ejemplos)
| Herramienta | Materiales | Puesto mínimo |
|---|---|---|
| Hacha de piedra | 2 sílex + 1 madera (mango) | Asset primitivo |
| Hacha de madera endurecida | 1 madera dura + 1 cuero (agarre) | Taller básico |
| Hacha de hierro (básica) | 3 hierro + 1 madera (mango) | Fragua pequeña |
| Hacha de hierro (refinada) | 3 hierro + 1 madera tratada + artesano Destreza >65 | Taller metalúrgico |
| Sierra de hierro | 4 hierro + madera + artesano Destreza >50 | Fragua con yunque |

### El rol del artesano
El colono que fabrica la herramienta afecta al tier de diseño resultante:
- **Destreza < 40:** solo puede producir diseño Básico.
- **Destreza 40–70:** puede producir diseño Mejorado.
- **Destreza > 70:** puede producir diseño Refinado (con el puesto adecuado).

Un artesano con alta Destreza en un buen taller produce herramientas de calidad superior que se traducen directamente en productividad de toda la colonia.

---

## Herramientas y el Early Game (Bootstrapping)

El ciclo inicial es:

```
1. INICIO: 12 colonos, oasis, sin herramientas fabricadas
2. Asset primitivo (tronco + piedra): fabricar hachas de piedra (muy lentas)
3. Con hachas de piedra: talar primeros árboles
4. Con madera: construir taller de artesano básico
5. Taller básico: fabricar hachas de madera/hueso (x0.5 eficiencia)
6. Con madera suficiente: construir primer edificio de leñadores con almacén
7. Explorar/reciclar ruinas: conseguir primer hierro
8. Fragua pequeña: primeras hachas de hierro (×1.0 — eficiencia base)
```

La cadena es lenta al inicio por diseño. Cada mejora de herramienta se nota inmediatamente en la velocidad de producción. El jugador aprende el valor de invertir en artesanía de calidad.

---

## Integración con Otros Sistemas

### Eficiencia de zona (ver `zone-system.md`)
Las herramientas son uno de los multiplicadores del panel de eficiencia:
```
Eficiencia zona = trabajadores × calidad_edificio × herramientas × atributos × clima
```

### Almacén de herramientas (ver `construccion/edificios`)
Asset externo del edificio de trabajadores. Capacidad = número de trabajadores del edificio. Si está vacío, penalización activa.

### Atributos del colono (ver `colonist-attributes.md`)
- **Destreza** del fabricante → tier de diseño de la herramienta producida.
- **Atributo del trabajo** del usuario → la herramienta amplifica (o no) ese atributo.

## Herramientas en Expediciones

Los exploradores llevan herramientas consigo al salir al mundo exterior. Si el colono muere en expedición, sus herramientas **se pierden definitivamente**. No hay recuperación automática ni queda rastro en el mapa.

Esto hace que equipar expediciones sea una decisión de riesgo real: enviar hachas de hierro refinadas en lugar de herramientas básicas acelera la expedición, pero su pérdida tiene coste significativo para la colonia.

---

## Herramientas del Mundo Antiguo (Ruinas)

En las ruinas se pueden encontrar herramientas fabricadas con tecnología del mundo anterior — potencialmente de tier 5 o superior, con diseños que la colonia no puede replicar aún.

- Son objetos únicos o muy escasos — no hay dos iguales.
- Pueden ser la única forma de acceder a cierta calidad de herramienta antes de desbloquear la metalurgia avanzada. Encontrar una sierra de acero en una ruina puede ser un hito de partida.
- Se deterioran igual que cualquier herramienta, pero al romperse no se pueden replicar (a menos que se haya investigado el tier correspondiente).
- Añaden un incentivo poderoso para explorar activamente.

---

## Equipamiento Animal (Subsistema)

Los animales de tiro y carga necesitan equipamiento para trabajar eficientemente. Funciona como una categoría separada dentro del sistema de herramientas, con su propia lógica:

| Equipamiento | Animal | Función | Atributo artesano |
|---|---|---|---|
| **Arreos básicos** | Buey, caballo, burro | Tiro y transporte de carga | Destreza |
| **Albarda** | Burro, caballo | Transporte de carga a lomo | Destreza |
| **Yugo** | Buey | Tiro de arado o carro | Destreza + Fuerza |
| **Collar de tiro** | Caballo | Tiro eficiente sin presión en el cuello | Destreza (requiere tech) |

- Sin equipamiento adecuado, el animal puede trabajar pero con penalización severa de eficiencia (y posible daño al animal a largo plazo).
- El equipamiento animal se fabrica en el taller artesanal con cuero, madera y metal.
- Se desgasta y necesita reparación igual que las demás herramientas.
- Se gestiona desde el sistema de ganadería, pero comparte los materiales y el taller del sistema de herramientas.

---

## Reparación de Herramientas

La reparación **siempre ocurre en el taller artesanal**, nunca en la zona de trabajo.

### Flujo de reparación
1. El sistema detecta herramientas deterioradas por debajo del umbral de reparación.
2. Un transportista las recoge del almacén de herramientas de la zona y las lleva al taller.
3. El artesano del taller las repara (consume materiales + tiempo).
4. El transportista las devuelve al almacén de origen.

El jugador no gestiona esto manualmente — el sistema de transportistas lo maneja. Pero sí tiene impacto: mientras la herramienta está en reparación, la zona trabaja con una herramienta menos.

Esto crea un incentivo para tener **herramientas de reserva** en el almacén global, para cubrir el hueco durante las reparaciones.

---