> **Nota de actualización (2026-11-21).** Borrador de entrada. Donde choca con `docs/00-vision/descripcion-del-juego.md`, manda la descripción. El destino de cada sección está en `docs/10-sistemas/trazabilidad-borradores.md`. En este archivo:
> - La taberna como lugar de ocio y el festín de cosecha van a `colonos/ocio` (D31); `produccion/cocina` los abastece. Ya no se aplazan.
> - Las adicciones al alcohol siguen fuera de alcance (§9).
> - Prioridad (mapa de sistemas): cocina básica en el vertical slice; taberna y fermentación, en la visión completa.

## Concepto Central

Comer no es solo cubrir una barra de hambre. Lo que come un colono, cómo se ha preparado y con qué variedad, determina su resistencia a las enfermedades, su rendimiento en el trabajo, su tolerancia al frío y su estado de ánimo.

Una colonia que solo come pan de mijo sobrevive. Una que come pan, queso, guiso de legumbres, fruta seca y toma un vaso de vino en las fiestas de cosecha, prospera de forma diferente y visible.

Dos principios rigen el sistema:
1. **La variedad de nutrientes se recompensa activamente.** Combinar distintas categorías de alimentos produce beneficios que ningún alimento por sí solo puede dar.
2. **La cocina es transformación, no magia.** Cocinar convierte ingredientes buenos en comida mejor. No puede compensar ingredientes inexistentes.

---

## Categorías de Nutrientes

Los alimentos se clasifican en cinco categorías nutricionales. Cada categoría cubierta en la dieta de un colono durante la semana aporta un efecto. La variedad se acumula.

| Categoría | Fuentes principales | Efecto si presente |
|---|---|---|
| **Energía** (carbohidratos y almidones) | Cereales, raíces, tubérculos, miel, fruta | Necesidad calórica base cubierta. Sin ella, el colono sufre penalización de rendimiento por hambre |
| **Proteína** | Carne, pescado, legumbres, huevos, queso, lácteos | +10% velocidad de recuperación de lesiones. Contribuye al desarrollo de atributos físicos |
| **Grasa** | Aceite (oliva, girasol, linaza), leche entera, carne grasa, frutos secos | Reduce la penalización de frío en invierno. Necesaria para absorber ciertas vitaminas |
| **Vitaminas y micronutrientes** | Frutas, hortalizas, hierbas aromáticas, cebolla, ajo | +15% resistencia a enfermedades (contribuye al atributo Salud temporalmente). Previene carencias |
| **Hidratación alimentaria** | Sopas y guisos, fruta fresca, lácteos líquidos, infusiones | Reduce el consumo diario de agua potable del colono (~20%). Especialmente importante en verano |

### El Bonus de Variedad

La dieta semanal de un colono acumula cuántas categorías distintas ha cubierto:

| Categorías cubiertas | Efecto acumulado |
|---|---|
| 1 (solo energía) | Hambre cubierta. Sin más beneficio |
| 2 | Sin penalización activa. Colono funcional |
| 3 | Leve bonus de rendimiento (+5%). Colono bien nutrido |
| 4 | Bonus de rendimiento y moral (+5% rendimiento, +ánimo leve permanente) |
| 5 (todas) | **Dieta completa:** +10% rendimiento, resistencia a enfermedades, bonus de ánimo sostenido, desarrollo de atributos ligeramente acelerado |

El jugador no gestiona la dieta de cada colono individualmente. Gestiona **qué alimentos hay disponibles** en los almacenes. Los colonos comen lo que encuentran, con preferencia por los alimentos que más les gustan o a los que tienen afinidad cultural (esto varía por colono como rasgo menor). Si la variedad está disponible, los colonos la toman sola.

---

## Dieta Semanal y Deficiencias

El sistema lleva un registro de lo que ha comido cada colono en los **últimos 7 días**.

### Carencias por categoría prolongada

Si una categoría falta durante más de 2 semanas consecutivas:

| Carencia | Penalización activa |
|---|---|
| Sin energía | Hambre → rendimiento muy bajo, moral en picado |
| Sin proteína >2 semanas | Recuperación de lesiones −30%. Atributos físicos no se desarrollan |
| Sin grasa >2 semanas | Penalización de frío doblada en invierno |
| Sin vitaminas >3 semanas | Riesgo de enfermedad x2. El colono es más vulnerable a brotes |
| Sin hidratación alimentaria | Sin efecto propio (se compensa con agua potable), pero exige más agua del sistema hídrico |

Las carencias se visualizan en el panel del colono con un indicador cualitativo ("alimentación deficiente — le falta variedad") sin mostrar números internos.

---

## Sistema de Recetas

Las recetas son la mecánica que convierte ingredientes en comida cocinada con mayor valor nutricional y mejor cobertura de categorías. No son fabricación manual — el cocinero las ejecuta automáticamente según disponibilidad e instrucciones del jugador.

### Cómo funcionan las recetas

Cada receta define:
- **Ingredientes necesarios** (con margen de sustitución en algunas)
- **Categorías nutricionales que cubre**
- **Calidad máxima alcanzable** (limitada por la calidad de los ingredientes)
- **Tiempo de preparación** (afecta cuántas raciones produce el cocinero por jornada)
- **Infraestructura necesaria** (hogar simple, horno, ahumadero...)

El cocinero selecciona automáticamente la mejor receta posible con los ingredientes disponibles, respetando las prioridades que el jugador configura desde el panel de cocina ("priorizar recetas con proteína", "hacer reservas de pan para el invierno", etc.).

### Descubrimiento de Recetas

| Método | Qué desbloquea |
|---|---|
| **Base** | Recetas primitivas: alimento asado, papilla de grano, caldo básico |
| **Práctica** | Recetas comunes que emergen de usar ingredientes disponibles con regularidad |
| **Investigador** | Recetas más complejas (combinaciones no obvias, técnicas de procesado) |
| **Libros de ruinas** | Recetas excepcionales o técnicas perdidas (destilación, recetas de alta cocina del mundo antiguo) |

Las recetas descubiertas por práctica reflejan lo que la colonia tiene disponible: si llevan temporadas con muchas legumbres, un cocinero hábil acabará desarrollando mejores formas de prepararlas.

---

## Catálogo de Recetas (base)

### Recetas de Energía

| Receta | Ingredientes | Categorías cubiertas | Infraestructura | Desbloqueo |
|---|---|---|---|---|
| **Papilla de grano** | Grano molido + agua | Energía | Hogar + olla | Base |
| **Pan plano** | Harina + agua + sal | Energía | Hogar (piedra caliente) | Práctica |
| **Pan de horno** | Harina + agua + levadura natural | Energía (mayor calidad) | Horno de pan | Práctica |
| **Gachas con aceite** | Grano + aceite | Energía + Grasa | Hogar | Práctica |
| **Puré de raíces** | Nabo / remolacha + grasa | Energía + Grasa | Hogar + olla | Práctica |

### Recetas con Proteína

| Receta | Ingredientes | Categorías cubiertas | Infraestructura | Desbloqueo |
|---|---|---|---|---|
| **Carne asada** | Carne fresca | Proteína + Grasa | Hogar o brasa | Base |
| **Guiso de legumbres** | Legumbres + agua + cebolla | Proteína + Vitaminas | Hogar + olla | Práctica |
| **Guiso de carne y raíces** | Carne + nabo/zanahoria + hierbas | Proteína + Energía + Vitaminas | Hogar + olla | Práctica |
| **Potaje completo** | Legumbres + verdura + aceite + hierbas | Proteína + Vitaminas + Grasa + Hidratación | Hogar + olla | Investigador |
| **Tortilla / revuelto de huevo** | Huevos + aceite + hierbas | Proteína + Grasa + Vitaminas | Hogar | Práctica |
| **Queso fresco** | Leche + cuajo | Proteína + Grasa + Hidratación | Prensa de queso | Práctica |

### Recetas Completas (todas las categorías)

| Receta | Ingredientes | Infraestructura | Desbloqueo |
|---|---|---|---|
| **Olla completa** | Carne + legumbres + verdura + aceite + grano | Hogar grande o cocina | Investigador |
| **Festín de cosecha** | Múltiples ingredientes estacionales + bebida fermentada | Cocina + almacén con excedente | Evento especial |
| **Plato del mundo antiguo** | Según receta del libro | Según receta | Libro de ruinas |

### Conservas y Elaborados (sin receta de cocina activa)

Estos productos se elaboran una vez y se consumen directamente, sin necesidad de cocinero:

| Producto | Proceso | Vida útil | Categorías |
|---|---|---|---|
| **Pan seco / bizcocho de viaje** | Pan horneado dos veces, secado | Meses | Energía |
| **Cecina / tasajo** | Carne seca + sal | Meses | Proteína |
| **Queso curado** | Queso fresco + curado | Semanas–meses | Proteína + Grasa |
| **Fruta seca** | Fruta al sol (higos, uvas pasas, dátiles) | Meses | Energía + Vitaminas |
| **Aceitunas en salmuera** | Aceitunas + sal + agua | Meses | Grasa + Vitaminas |
| **Encurtidos** | Verdura + vinagre o sal | Semanas | Vitaminas |
| **Miel** | Directamente de la colmena | Años (no caduca) | Energía + Vitaminas (pequeña) |

---

## Fermentación

La fermentación es una tecnología de conservación y transformación. Convierte ingredientes perecederos en productos de larga duración con propiedades nuevas.

### Fermentación Láctica

Usa bacterias naturales del entorno (presentes en la leche, las verduras, el aire). No requiere ningún ingrediente adicional — solo tiempo, recipientes y condiciones de temperatura.

| Producto | Ingredientes | Tiempo | Vida útil resultante | Notas |
|---|---|---|---|---|
| **Yogur** | Leche + cultivo iniciador (de yogur previo) | 1–2 días | 1–2 semanas | Más digestible que la leche fresca |
| **Kéfir** | Leche + gránulos de kéfir | 1–2 días | 1–2 semanas | Ligeramente alcohólico (<1%) — no cuenta como bebida alcohólica |
| **Queso fresco** | Leche + cuajo + sal | 3–7 días | 2–3 semanas | |
| **Queso curado** | Queso fresco + tiempo + condiciones | Semanas–meses | Meses | Requiere bodega fresca y húmeda |
| **Chucrut / verdura fermentada** | Col u otra verdura + sal | 1–3 semanas | Meses | Conserva vitaminas mejor que el secado. Mejora la digestión |
| **Vinagre** | Vino o fruta fermentada + oxígeno | Semanas | Indefinido | Conservante para encurtidos |

La fermentación láctica **no requiere tecnología desbloqueada** — surge naturalmente con práctica. El jugador solo necesita la infraestructura (recipientes cerámicos, bodega fresca).

### Fermentación Alcohólica

Convierte azúcares en alcohol mediante levaduras. El resultado tiene propiedades muy distintas al ingrediente original y efectos específicos sobre los colonos.

#### Cadenas de producción

```
CERVEZA
  Cebada malteada (grano germinado + secado)
    ↓ maceración en agua caliente
  Mosto de cebada
    ↓ fermentación (7–14 días con levadura natural o cultivada)
  Cerveza joven [bebible, baja graduación]
    ↓ maduración opcional (1–4 semanas)
  Cerveza [lista para consumo]

VINO
  Uva madura (u otra fruta azucarada: higos, granadas)
    ↓ prensado
  Mosto de uva
    ↓ fermentación (1–3 semanas con levadura natural de la piel)
  Vino joven [bebible]
    ↓ maduración en barril (semanas–meses)
  Vino [mayor calidad, mayor vida útil]

HIDROMIEL
  Miel + agua
    ↓ fermentación (2–4 semanas)
  Hidromiel [bebida alcohólica suave, muy apreciada por su rareza]

AGUARDIENTE / DESTILADO (tecnología avanzada)
  Cerveza o vino
    ↓ destilación (alambique — activo funcional)
  Aguardiente [alta graduación, vida útil indefinida, uso medicinal y recreativo]
```

#### Infraestructura necesaria

| Proceso | Activo funcional |
|---|---|
| Malteado de cebada | Subzona de germinación + área de secado |
| Fermentación básica | Recipientes de cerámica de gran tamaño (tinaja) |
| Maduración en barril | Barril de madera (requiere carpintería avanzada), bodega fresca |
| Destilación | Alambique (activo funcional de tecnología avanzada) |

---

## La Taberna

La taberna es el edificio donde se **suministran bebidas alcohólicas** a los colonos durante su tiempo libre. No es un almacén pasivo — es un espacio social activo.

### Estructura como zona

```
ZONA TABERNA
├── Edificio: taberna (con activos funcionales de mostrador y asientos)
├── Subzona: bodega adjunta (almacenamiento de bebidas fermentadas)
└── (opcional) Subzona: terraza o espacio abierto exterior
```

### Mecánica de suministro

- Los colonos visitan la taberna durante su **tiempo libre**, no en jornada de trabajo.
- El jugador configura una **ración diaria** por colono (ninguna / moderada / generosa).
- La taberna requiere tener bebidas en stock. Sin stock, no hay efecto.

| Ración | Efecto |
|---|---|
| **Ninguna** | Sin efecto. El colono no visita la taberna |
| **Moderada** (1 ración/día en días de descanso) | Bonus de ánimo moderado. Refuerza vínculos sociales si va con otros colonos |
| **Generosa** (ración diaria) | Bonus de ánimo mayor, pero productividad ligeramente reducida al día siguiente. Consumo de stock más rápido |

> La taberna también puede ser el escenario de eventos sociales espontáneos equivalentes a la hoguera nocturna — requiere tener bebidas disponibles y tiempo libre coincidente entre colonos.

### La Taberna sin Alcohol: Infusiones y Caldos

Antes de tener fermentación alcohólica, la taberna puede funcionar como **espacio social con infusiones y caldos calientes** (hierbas, raíces, miel disuelta en agua caliente). El bonus de ánimo es menor, pero el edificio ya tiene valor social desde el early game sin esperar a tener vino o cerveza.

---

## Infraestructura de Cocina

### Zona de Cocina Básica (early game)

```
ZONA COCINA
├── Edificio: cocina (activos funcionales: hogar + almacén de utensilios)
├── Subzona: almacén de alimentos frescos
└── Subzona: despensa (alimentos preparados)
```

Produce: papilla, caldo, carne asada, pan plano, guisos simples.

### Cocina Completa (mid game)

```
ZONA COCINA
├── Edificio: cocina amplia
│   ├── Activo: hogar grande
│   ├── Activo: horno de pan
│   ├── Activo: mesa de preparación
│   └── Activo: almacén de utensilios
├── Subzona: almacén de alimentos frescos
├── Subzona: despensa (alimentos preparados)
└── Subzona: bodega (fermentados, conservas, queso curado)
```

Produce todas las recetas desbloqueadas por el jugador.

### Separación entre Cocina y Taberna

La cocina produce comida para el almacenamiento y consumo diario. La taberna suministra bebidas durante el tiempo libre. Son zonas distintas, aunque pueden estar físicamente adyacentes.

El cocinero trabaja en la cocina. El tabernero (si se asigna un rol específico) gestiona el stock de la taberna y atiende a los colonos. Sin tabernero asignado, los colonos se sirven solos — menos eficiente y con mayor desperdicio de stock.

---

## El Cocinero

El cocinero es el colono asignado a la zona de cocina.

| Atributo | Efecto |
|---|---|
| **Destreza** | Calidad de los platos elaborados. Un cocinero hábil puede mejorar un nivel de calidad respecto a los ingredientes |
| **Conocimiento Natural** | Identifica combinaciones de ingredientes óptimas. Desbloquea recetas por práctica más rápido |
| **Creatividad** | Permite al cocinero desarrollar variantes de recetas existentes o combinar ingredientes de formas inesperadas |

Un cocinero excepcional puede **superar la calidad de los ingredientes** — hacer un guiso de calidad Superior con ingredientes Estándar si domina la técnica. Es uno de los roles más diferenciales en una colonia avanzada.

---

## Alimentos Especiales y Eventos

### Festín de Cosecha

Evento social especial que puede ocurrir en otoño si se cumplen las condiciones:
- Almacén con excedente de alimentos (cantidad umbral TBD)
- Bebida fermentada disponible
- Plaza o espacio abierto con capacidad suficiente

**Efecto:** Bonus de ánimo muy alto para todos los colonos participantes. Refuerza vínculos sociales. Consumo significativo de reservas de alimento y bebida.

El jugador no activa el festín manualmente — ocurre cuando las condiciones se dan, y el jugador puede inhibirlo cerrando el acceso al almacén o reduciendo el stock de bebida.

### Alimentos Medicinales

Algunos alimentos tienen propiedades que cruzan con el sistema de medicina (ver `medicine.md`):

| Alimento | Propiedad medicinal |
|---|---|
| Ajo | Antibacteriano leve. Reduce propagación de enfermedades si es parte habitual de la dieta |
| Miel | Apósito natural. Tratamiento de heridas en ausencia de otros recursos médicos |
| Hierbas aromáticas (romero, tomillo) | Digestivas, antiinflamatorias leves |
| Sauce (corteza en infusión) | Analgésico natural (aspirinoide). Requiere conocimiento herbolario |
| Amapola (uso controlado) | Analgésico potente. Requiere tecnología médica para uso correcto |

## Notas de Implementación Futura

- **Adicciones al alcohol:** Mecánica contemplada para fases avanzadas del desarrollo. No está en el scope inicial.

