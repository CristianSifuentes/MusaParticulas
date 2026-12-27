# Pendientes

Lo que falta después de integrar las escenas 1–42 en `develop`, ordenado de lo más abstracto a lo más concreto.
Cada punto dice por qué importa y qué lo destraba. Las preguntas al cliente (G) están en [`evolucion.md`](evolucion.md)
y en el documento compartido «Musa: preguntas abiertas para el cliente».

## 1. Lo que decide el negocio (no se resuelve con código)

| Tema | Lo que asume hoy el código | Qué lo destraba |
|---|---|---|
| G6 · ¿En qué moneda están los precios? | USD (`Dinero.MonedaBase`) | Respuesta del cliente |
| G7 · ¿Quién absorbe el descuento: Musa o la galería? | Musa; la comisión se calcula antes del descuento | Respuesta del cliente |
| G9–G13 · Piso de negociación, cancelar una parte, umbrales por moneda, recuperar el precio acordado, apartar al aceptar | Supuestos provisionales escritos en cada escena | Reunión con el cliente |
| R9 · El óleo «original» con stock 399 | No se corrige con un `if` | Que el cliente aclare el dato |
| G1–G5 · La red social para artistas | Solo propuesta (DC11–DC13) | Decidir qué es Musa: tienda, plataforma o comunidad |
