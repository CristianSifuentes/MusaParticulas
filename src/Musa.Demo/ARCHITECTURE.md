# ARCHITECTURE.md · Musa demo en consola

> Folleto de entrada para quien herede este código. Dice qué es, qué **no** es, dónde va cada cambio, qué se decidió (y qué se descartó), qué riesgos se aceptaron y qué pruebas vigilan que todo siga cumpliendo lo prometido. Sigue la plantilla del anexo I del *Plan estratégico FDE v2*.
>
> Regla: este archivo se actualiza **en el mismo commit** que cambia la estructura. Una decisión que no está escrita no existe.

## Propósito

Mostrarle a un cliente, y en una entrevista técnica, que el código de una tienda online de arte puede **crecer sin reescribirse**. Usa las 9 tablas reales de la base Musa y recorre 14 escenas: los 11 conceptos de diseño (Alan Kay, OOP, SOLID, DI, async, paralelo, eventos, Rx, acoplamiento, composición) y tres evoluciones reales (ventas por subdivisión, organigrama, variantes).

**Criterio de éxito:** cada requerimiento nuevo **agrega** piezas y ajusta pocas; las pruebas escritas antes del cambio siguen en verde sin cambiar sus expectativas.
