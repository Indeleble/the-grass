## Informe de sesión: r6-rev-historias (revisión de historias, solo lectura)
Rama: sesion/r6-rev-historias · Commits: 0 · Árbol limpio: sí
Hecho: he revisado hidrología 005-029 y caminos 003-022, con sus dos épicas. Las he contrastado con las especificaciones aprobadas, con `pruebas.md`, con ADR-0001, 0013, 0014 y 0016, con `agua-nucleo.md` y con el código de `src/`. Las dependencias de otras épicas existen todas y están hechas, salvo bucle-y-hash 012, que está «Implementada».

### Problemas, de más a menos grave

**Bloquean o cambian el diseño**
- **Hidrología 007 (alta) [PREGUNTA]:** la historia contradice CA-19c y una regla aprobada. La regla 15 de la especificación (línea 92, «relleno bajo agua») y CA-19c dicen que el agua desplazada sube la lámina de las celdas conectadas en el acto. La historia aplica en cambio `agua-nucleo.md` §7, que está en borrador: el agua se queda en la celda y sale por las caras. ADR-0001 D3 no decide este punto, así que manda la especificación, y una historia no puede rebajar un criterio aprobado. Corrección: o se implementa lo que dice la especificación, o se pasa el cambio por /propagate-design-change antes de empezar.
- **Cableado que ninguna historia hace (alta):**
  - `tools/SimCli/Program.cs` construye `SimulationStep(time, queue, [])` y `SimulationWorld(..., [])`, sin procesos ni estados. Ninguna historia de hidrología registra los procesos del agua, el hash ni el guardado en SimCli o en el juego. Caminos 022 lo amplía «solo para caminos». Sin esto no hay soak del agua ni se puede comprobar CA-02a ni CA-22a de verdad.
  - Nadie registra los comandos de caminos (`roads.build` y los de editar) en un `CommandTypeRegistry` ni sus códecs en una raíz de composición.
  - Nadie conecta `IWaterSolver` en `src/Game`.
  - Corrección: una historia de raíz de composición para cada épica, o ampliar hidrología 015 y caminos 022 con el archivo nombrado. [PREGUNTA: dónde vive la raíz de composición del mundo real]
- **Caminos, sin cobertura (alta):**
  - El «agua de un sitio» no tiene historia: estado guardado por sitio, histéresis y `cadencia_lamina_caminos_pasos` (CA-36, CA-72, CA-74, CA-97).
  - Tampoco la geometría de la pasarela: tablero que no corta el terreno, pilares, altura libre bajo el tablero y paso entre tablero y terreno (CA-36c, CA-60 a 62c, CA-62f a 62k). Caminos 017 y 018 no los incluyen.
  - Propuesta: dos historias nuevas, o ampliar la 016 y la 017.

**Media**
- **Caminos 003:** faltan estados de la especificación («Estados y transiciones», líneas 238-258): Cancelado, Partido, Desmantelando y Desmantelado. Además, «Bloqueado → el estado del que venía» obliga a guardar el estado anterior. Corrección: lista completa de estados y transiciones según la tabla.
- **Caminos 005:** dice que no hay criterios de uniones en `pruebas.md`, pero existen CA-94 y CA-95, y también CA-98 (huella en celdas). Hay que citarlos. Además, TD-245 y TD-305 deben resolverse antes, porque si no la historia pasa de 6 archivos.
- **Caminos 004:**
  - `IWorldReaders` es una interfaz marcador vacía. La historia tiene que añadirle el lector de la red (`src/Simulation/Preview/IWorldReaders.cs`), que no figura en «Archivos».
  - El criterio sobre TD-204 solo es comprobable si se amplía el test de arquitectura; hay que nombrar ese test.
- **Caminos 010 [PREGUNTA]:** «sin puerto de terraformación, el plano que la necesite se rechaza» deja sin construir la rasante fija y todo ajuste del terreno en modo de validación. Es una decisión de diseño.
- **Caminos 016, 019 y 021:**
  - Ninguna historia implementa el contrato publicado `IPassability` de ADR-0014: `ZoneOf`, `StepCostMs`, `StepsClosedThisStep`…
  - `RouteGridStep` y `DailyChangeStep` son estado (ADR-0014, líneas 141 y 346), pero la 021 no los guarda ni los mete en el hash.
- **Hidrología 011 y 017, y caminos 002:** registrar una tabla de `data/` exige tocar tres sitios:
  - `tools/SimCli/Program.cs` (`LoadContent`);
  - `DataFolderTests.LoadBaseGame`;
  - `Time/WorldTimeDataTests.cs`, que tiene su propia lista duplicada.

  Las historias dicen «el archivo donde se registran» o nada (la 017). Corrección: nombrar los tres. Con SimCli quedan en 6 archivos sin contar tests.
- **Hidrología 029:** el criterio de «falla al arrancar sin compute» necesita cableado en `src/Game` que no está en «Archivos». La propia historia admite que se dividirá: conviene dividirla ya (proyecto y búferes, núcleo, lecturas asíncronas).
- **Hidrología 023 [PREGUNTA]:** CA-14a de `pruebas.md` dice 1.000 m³; ADR-0013 D6 da 995. Hay que propagar el cambio a `pruebas.md`, no solo anotarlo en la historia.
- **«Lista dorada de procesos»** (hidrología 015, caminos 016): la única lista dorada (`Loop/ProcessScheduleTests.cs:93`) es de procesos falsos; no hay una lista real del juego. Corrección: decir qué archivo y qué test.

**Menor**
- **Hidrología 005:** cita CA-22a, que es el hash de un año en dos procesos y cubre la 015. Lo que prueba la 005 son los criterios de §11 (hilos, reparto, activación).
- **Hidrología 009 y 010:** usan parámetros de la 011 (`n_manning_asentamiento`, `profundidad_visible_min_m`, `dias_*_asentamiento`), pero solo dependen de la 002. Hay que añadir la dependencia de la 011 o pasar los parámetros como argumentos explícitos.
- **Hidrología 012:** el propósito `hydrology.flood_peak_day` necesita su archivo de propósitos (precedente: `LifecycleRollPurposes.cs`), que no está en «Archivos».
- **Hidrología 006 y 024:** la parte de CA-15h sobre el saldo («el aporte no usa todavía el saldo») es de la 024, y la 024 no la cita.
- **Hidrología 008:** depende de `WaitSummary` y del contrato de la 002, que está en curso; no lo he podido verificar.
- **Hidrología 020:** «tolerancia: se fija en el test» no es comprobable de antemano. Hay que fijarla en la historia.
- **Caminos 012:** `RoadMovementParameters` en `Roads/` duplicaría el registro tipado que crea el binding de la 002. Hay que usar el de la 002.
- **Caminos 013:** cubre CA-83, 83b y 83c sin citarlos, y no dice de qué puerto llega el acopio.
- **Caminos 020:** falta CA-53h (el rescate no suma travesía).
- **Caminos 002 y 017:** no citan CA-68 ni CA-84, la validación de `altura_libre_min_m` y `altura_pilar_max_m`.

### Sin problemas encontrados
Hidrología 008 (salvo lo dicho), 013, 014, 018, 019, 021, 022, 025 a 028. Caminos 006, 007, 008, 009, 011, 014, 015, 017, 018, 022 (salvo la raíz de composición).

### Huecos de cobertura
- **Hidrología, sin historia ni exclusión en la épica:**
  - balance anual completo: CA-02a;
  - lluvia idéntica con o sin vegetación: CA-06b;
  - publicación diaria frente al estado: CA-08e;
  - molino: CA-15g;
  - lo que no se publica a caminos y la pasarela bajo el agua: CA-18d, CA-19g;
  - cortes de columna con W y W_max: CA-19d;
  - cauce que pierde agua al acuífero: CA-20c;
  - evaporación de la charca y su excepción, y el benchmark: CA-28, CA-28b, CA-28c;
  - primer día y cambio de estación: CA-31, CA-32;
  - parte de CA-33 (`tormentas_por_estacion`, aplazada sin historia).

  Tampoco tienen historia la publicación de la foto de H (la 022 la deja fuera, y la necesitan el barro de caminos, el suelo y la vegetación) ni el núcleo de humedad en GPU (la 029 remite a una «historia posterior» que no existe).
- **Caminos:** además de lo dicho arriba, CA-62d/e, 62l a 62t, 63, 65 a 67b, 69d-f/h, 71b, 76 a 78, 82, 86 y 93 dependen de obras o de terraformación, y CA-80, 80b, 81, 87 a 89, 96 y 99 son avisos. La épica solo excluye CA-49 a 51 y CA-53c-z, así que hay que ampliar la lista de exclusiones o asignarlos. Tampoco tienen dueño CA-85, CA-91, CA-92 (acopio y almacenamiento) ni CA-09.

### Lo que no he revisado
- Los valores numéricos de los criterios (CA-29 a 31, CA-42, CA-30, CA-41) contra las fórmulas F1 a F5. No he hecho las cuentas.
- El texto completo de ADR-0013, ADR-0016 y ADR-0020 D7: lo he contrastado a través de `agua-nucleo.md`.
- El encaje con los contratos de hidrología 002-004, que están en curso.

Para la principal:
- Índices o agregados: épicas de hidrología y caminos (lista de exclusiones e historias nuevas).
- Propagaciones: CA-14a (995 frente a 1.000), CA-19c (relleno bajo agua) si se acepta lo que aplica la historia.
- Memoria: registrar una tabla de `data/` obliga a tocar tres archivos (SimCli y dos cargadores de tests); conviene unificar los cargadores.
- Pendiente: decidir la raíz de composición (SimCli y Game) para el agua y los caminos.