# Historia 036: Decidir dónde viven los lectores de la vista previa

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1g)
> **Estado**: Hecha (2027-01-02)
> **Capa**: Base
> **Tipo**: Datos (documento)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: el último círculo. `Preview/IWorldReaders.cs` reúne los lectores de caminos y de terraformación, y esos dos sistemas usan `Preview` para sus evaluadores. ADR-0016 D8 (aprobado) fija dónde van los lectores de captura, así que no se puede deshacer solo moviendo archivos.
**Qué hace**: propone una nota al ADR-0016 con la separación de los contratos y cuenta los archivos de las historias de código que salgan.
**Especificación**: N/A (calidad interna) · **ADR**: ADR-0016 D1, D7 y D8 (aprobado; es el que se anota) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

**Decidido por el usuario, 2027-01-01** (carpeta nueva autorizada; el texto de la nota al ADR-0016 se le enseña antes de aplicarlo): lo común (`PreviewResult`, avisos) se queda en `Preview`, sin conocer a nadie. Cada sistema define en su carpeta el contrato de lo que lee. Lo que junta todos los lectores (`IWorldReaders`, `WorldCapture` y los `Capture…`) pasa a una carpeta por encima de los sistemas, `Preview/Captures`. Carpeta nueva: la autoriza el usuario.

## Criterios de aceptación
- [x] CA-H036-1: la propuesta lista cada tipo de `Preview/` con su carpeta de destino y sus usuarios, medidos en el código.
- [x] CA-H036-2: con ese reparto, el grafo de la 002 no tiene círculos; se comprueba calculándolo, no a ojo.
- [x] CA-H036-3: la nota al ADR-0016 está escrita y el usuario la ha aprobado.
- [x] CA-H036-4: las historias de código están en esta épica, con 5 archivos o menos cada una, y la fila P1 de la épica las cita.

## Archivos
**0 de producción.** Documentos: `docs/40-decisiones/adr-0016-geometria-compartida.md` (aprobado: lo edita la principal) y fichas nuevas de esta épica.

## Fuera de alcance
El código.

## Dependencias
Depende de: 002 y de la decisión del usuario. Conviene después de 023 a 035, con el círculo ya reducido a este.

## Evidencias
**Fallo inicial**: N/A (documento)
**Verde final** (2027-01-01): propuesta en `production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`, nota aplicada al ADR-0016 con la aprobación del usuario, historias 060 a 075.

## Revisión de código
Revisión de la principal (documento, sin código): aprobada; el grafo sin círculos es un cálculo previo que confirmará `FolderCyclesTests` en cada historia.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (N/A: documento.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración. (Revisión de la principal: documento.)

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aceptado por el usuario (2027-01-02): tareas internas, no visibles
