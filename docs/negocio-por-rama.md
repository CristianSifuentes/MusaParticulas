# Musa, rama por rama: el porqué de negocio

> Para cada rama de MusaEvolutivo: qué necesitaba el negocio, en qué estación del **Plan estratégico FDE v2** ocurrió, qué preguntas aparecieron y por qué el código terminó así y no de otra forma.
> El documento técnico hermano (`tecnica-por-rama`) cuenta qué conceptos de C# y de arquitectura entraron en cada rama.

## Cómo leer este documento

**El cliente.** Musa es una tienda online de arte con 9 tablas reales (países, sucursales, empleados, tipos de cliente, clientes, categorías, productos, pedidos y sus líneas), 39 productos, 100 clientes y 100 pedidos en Argentina, Chile y el resto de América. El demo existe para mostrarle a ese cliente, y en una entrevista, que su código puede **crecer sin reescribirse**.

**El método.** Cada rama cae en una estación del plan. Recordatorio corto:

| # | Estación | Lo que se decide | La puerta |
|---|---|---|---|
| 1 | Intención | Quién pide, quién paga, qué duele | Sabemos quién firma |
| 2 | Descubrimiento | El problema con las palabras del cliente; glosario; v1 y «después» | El cliente confirma la bitácora |
| 3 | Auditoría | Los casos reales como distribución, con criticidad | Los volúmenes suman el total |
| 4 | Tamaño justo | El escalón mínimo que resuelve cada caso | Nada más complejo de lo necesario |
| 5 | Spec de una página | Qué hace y, sobre todo, qué **no** hace | Firmada por quien aprueba el riesgo |
| 6 | Arquitectura | Estilo, decisiones con descartes, funciones de aptitud | Las reglas se prueban sin base ni interfaz |
| 7 | Piloto | Mostrarle al decisor sus propios casos | El decisor aprueba seguir |
| 8 | Evaluar y blindar | Invariantes que bloquean el despliegue | Cero invariantes rotas |
| 9 | Integrar y desplegar | Sistemas reales, privilegio mínimo, observabilidad | Funciona con tráfico real |
| 10 | Medir y cerrar | Resultados contra el criterio del cliente | El decisor firma seguir, ajustar o cerrar |

**Las preguntas.** Las que tienen código (G1–G13, R1–R21, DC1–DC46) están escritas en `ARCHITECTURE.md` y `docs/evolucion.md` de MusaEvolutivo: son las preguntas **documentadas** del proceso. Las marcadas con ◇ son las preguntas que la rama responde, reconstruidas a partir del código y de los mensajes de commit; no hay un acta de reunión que las registre.

**Las versiones.** `v0.1` fundación · `v0.2` los 11 conceptos · `v0.3` de tienda a plataforma · `v0.4` mensajería confiable · `v0.5` distribuido sin caos · `v1.0` la versión que se muestra.

---

## Fase A · La fundación (v0.1)

Antes de mostrar nada, el negocio necesitaba algo creíble sobre qué mostrar. La fundación se construyó de lo abstracto a lo concreto: primero el lugar, después la célula, después cómo habla con el mundo.

### main · el repositorio existe

- **Estación:** Intención.
- **Por qué:** un repositorio con `.gitignore` y nada más. La decisión de negocio está antes del código: hay un cliente (Musa), un dolor (código que se reescribe con cada cambio) y un público (el cliente y un entrevistador).
- **◇ Preguntas:** ¿quién va a ver este demo y qué decisión queremos que tome? → el cliente, convencerse de que el sistema puede evolucionar; el entrevistador, ver criterio de arquitectura.

### feature/00-cascaron · el cascarón

- **Estación:** Arquitectura (el estilo antes que las piezas).
- **Qué necesitaba el negocio:** un demo que se pueda presentar **escena por escena**, en orden o saltando, sin que una escena rompa a otra. En una reunión con el cliente se elige qué mostrar según la conversación.
- **Por qué así:** una consola .NET 10 (cero infraestructura para el cliente: `dotnet run`), una sola voz para la pantalla (`Ui`) y un contrato por escena (`IEscena`: número, título, idea, analogía y la pregunta de entrevista). Un único lugar arma todo (la raíz de composición), y si falta una pieza, el demo **falla al arrancar** y no a mitad de la reunión.
- **◇ Preguntas:** ¿qué pasa si el demo se cae frente al cliente? → `ValidateOnBuild`. ¿Cómo se interrumpe una escena larga sin cerrar todo? → Ctrl+C cancela solo la escena.
- **Descartado:** una API web desde el inicio (infraestructura antes que negocio); una presentación con diapositivas (el plan pide código que funciona, no slides).

### feature/01-membrana-del-dominio · la célula

- **Estación:** Descubrimiento → Arquitectura.
- **Qué necesitaba el negocio:** que las reglas de Musa vivan en un solo lugar y no se puedan saltar: un pedido enviado no acepta líneas, un descuento no puede superar el subtotal, cada tipo de cliente tiene su descuento, el envío depende de qué se envía y a dónde.
- **Por qué así:** las 9 tablas se vuelven el vocabulario del código (glosario del cliente → nombres del código). `Pedido` es una **célula**: su estado solo cambia por mensajes y responde «sí» o «no, porque…» (`Resultado`). Una regla de negocio que no se cumple **no es un error del programa**: es una respuesta normal que el usuario debe leer (DC3).
- **Preguntas documentadas:** el precio de una línea, ¿es el de hoy o el del momento de la venta? → el del momento (la **foto**, DC5). ¿Cómo se agrega un tipo de cliente nuevo (VIP) sin tocar lo que funciona? → una regla nueva (abierto/cerrado).
- **◇ Preguntas:** ¿qué pasa con una promoción que descuenta más que el pedido? → `PromoMalHecha` se deja como anti-ejemplo: el contrato de Liskov se escribe y la membrana del pedido se defiende sola.
- **Descartado:** reglas repartidas en la interfaz o en la base; `switch` por tipo de cliente que crece con cada regla.

### feature/02-puertos-y-adaptadores · los enlaces de la célula

- **Estación:** Descubrimiento («¿qué sistemas o datos no se pueden tocar?») → Arquitectura.
- **Qué necesitaba el negocio:** mostrar el demo con **datos reales** de Musa sin poner en riesgo su base, y poder demostrar en vivo que el mismo código lee la base real.
- **Por qué así:** el demo usa por defecto filas reales copiadas en memoria (cero riesgo, cero dependencias) y, si el cliente quiere verlo contra su base, una variable (`MUSA_CONN`) cambia el origen a SQL Server **solo lectura** (DC2). El código que usa el catálogo no se entera de cuál recibió.
- **Restricción del cliente (la puerta de descubrimiento):** la base Musa **no se modifica** desde el demo. Por eso los pedidos nuevos viven en memoria, desde el 101 (la base ya tiene 100).
- **Preguntas documentadas:** el óleo «original» tiene stock 399, ¿es un error de la base o hay algo que no entendemos? → **R9, pregunta abierta para el cliente**; no se corrige con un `if`. Las categorías llamadas `'string'`, ¿son reales? → basura de pruebas con Swagger; se filtran en el borde.
- **Descartado:** datos inventados (pierde credibilidad frente al cliente); escribir en la base (riesgo sin beneficio para el demo).

### feature/03-hormonas · el torrente sanguíneo

- **Estación:** Arquitectura.
- **Qué necesitaba el negocio:** que cuando se vende algo, varias áreas reaccionen (inventario descuenta, el cliente recibe un aviso, se suman puntos de lealtad) **sin que Ventas tenga que conocerlas**. Mañana habrá más áreas.
- **Por qué así:** cada venta publica un hecho (`PedidoCreado`, `PedidoEnviado`) en un bus; quien quiera reaccionar se suscribe. Agregar un área nueva no toca Ventas.
- **◇ Preguntas:** si Notificaciones falla, ¿se cae la venta? → no: el bus desacopla y cada receptor falla aislado. ¿Ventas espera a que todos terminen? → no: publica y sigue.
- **Descartado:** el `event` de C# para integrar módulos (acopla y es síncrono, DC4); un broker real desde ya (infraestructura antes que negocio: llegó en la escena 30, cuando hizo falta).

### feature/04-caso-de-uso · el caso de uso · **v0.1**

- **Estación:** Arquitectura → Piloto.
- **Qué necesitaba el negocio:** un recorrido completo de «crear un pedido» que se pueda mostrar de punta a punta: leer catálogo, validar, aplicar el descuento del cliente, guardar y avisar.
- **Por qué así:** `ServicioPedidos` **orquesta sin calcular**: la célula decide, las reglas calculan, los puertos leen y guardan, el bus avisa. Solo depende de abstracciones, así cada pieza se puede cambiar o probar sola.
- **◇ Preguntas:** ¿dónde va una regla nueva de negocio? → en la célula o en una regla, nunca en el caso de uso. ¿Cuánto tarda crear un pedido si el catálogo es lento? → lee en paralelo.

---

## Fase A · Los 11 conceptos (v0.2)

Con la fundación lista, la estación es **Piloto**: mostrarle al decisor sus propios casos resueltos. Cada escena toma un principio de diseño y lo aplica a las tablas de Musa, para que el cliente vea el beneficio de negocio, no la teoría.

| Rama | Escena | El concepto | La pregunta de negocio que responde (◇) |
|---|---|---|---|
| feature/05-escena-01-alan-kay | 1 | Células que se hablan por mensajes | ¿Puede alguien dejar un pedido en un estado imposible? No: la célula rechaza el mensaje. |
| feature/06-escena-02-oop | 2 | Encapsulamiento, herencia, polimorfismo, abstracción | ¿Cómo se agrega un canal de aviso o un descuento sin romper lo que ya cobra bien? |
| feature/07-escena-03-interfaz-vs-abstracta | 3 | Interfaz = capacidad; abstracta = esqueleto | ¿Qué parte de los avisos es igual para todos los canales y qué cambia? |
| feature/08-escena-04-solid | 4 | SOLID: VIP sin tocar nada; la promo que viola Liskov | ¿Cuánto cuesta agregar el tipo VIP? Una clase y una línea. ¿Y una promoción mal hecha? La membrana la frena. |
| feature/09-escena-05-inyeccion | 5 | Inyección de dependencias y lifetimes | ¿Qué se comparte entre dos compras simultáneas y qué no? |
| feature/10-escena-06-asincronia | 6 | async/await, `WhenAll`, cancelación | ¿Por qué el demo no se congela esperando la base? ¿Se puede cancelar una consulta lenta? |
| feature/11-escena-07-paralelismo | 7 | Asíncrono (E/S) contra paralelo (CPU) | ¿Cuándo sirve usar todos los núcleos (calcular) y cuándo no (esperar)? |
| feature/12-escena-08-eventos | 8 | Ventas publica; Inventario y Notificaciones escuchan | ¿Qué pasa en el resto de la tienda cuando se vende algo? |
| feature/13-escena-09-reactiva | 9 | Rx.NET: ventas en vivo y un buscador con `Throttle` | ¿Cómo se ve el flujo de ventas en tiempo real? ¿Cómo evitar una consulta por cada tecla? |
| feature/14-escena-10-acoplamiento | 10 | Bajo acoplamiento: Lealtad llega con una línea | Si mañana piden puntos de lealtad, ¿cuánto se toca? Nada de Ventas. |
| feature/15-escena-11-composicion | 11 | Composición sobre herencia: envío con piezas | Frágil + internacional + asegurado: ¿una clase por combinación? No: piezas que se suman. |

**Por qué esta forma:** el plan dice que un cliente **pragmático compra evidencia**, no promesas. Cada escena imprime números reales (el bloc a $45.98, el pedido de $873.97, los envíos de $206.50 / $15.00 / $64.50) que después se volvieron las primeras funciones de aptitud (escena 14).

### feature/16-readme · **v0.2**

- **Estación:** Piloto («¿qué decisión queremos obtener y de quién?»).
- **Por qué:** el README es la puerta de entrada del cliente y del entrevistador: qué es, cómo se corre, qué escena muestra qué. Un demo que solo entiende su autor no consigue un sí.

---

## Fase B · De tienda a plataforma (v0.3)

Aquí el demo deja de ilustrar principios y empieza a **recibir requerimientos reales**. Cada rama sigue el mismo ritual: glosario → fijar lo actual con pruebas → expandir → cambiar lecturas → contraer. Y una regla: **lo de hoy es el caso más simple del modelo nuevo**.

### feature/17-escena-12-subdivision · llega un requerimiento nuevo

- **Estación:** Descubrimiento (el ejemplo canónico del plan: el pedido llega disfrazado).
- **Lo que pidió el cliente:** «ventas por estado».
- **Preguntas documentadas:** ¿qué es un «estado» en Chile y en Ecuador? → región en Chile, provincia en Ecuador: el término correcto es **subdivisión** (ISO 3166-2). El glosario se corrige antes que el código. ¿La venta se cuenta donde vive el cliente o a donde se envía? → a donde se envía, guardado como **foto** en el pedido.
- **Por qué así:** subdivisiones como **datos** (filas), no como `if (pais == "CL")` (DC6). Una célula nueva de Analítica escucha las ventas sin tocar Ventas.
- **Descartado:** columna «Estado» en Clientes (confunde con el estado del pedido).

### feature/18-escena-13-organigrama · el organigrama

- **Estación:** Descubrimiento → Arquitectura.
- **Lo que pidió el cliente:** ver las ventas por región y quién reporta a quién (AR, CL, EC) con una Dirección Regional nueva.
- **Preguntas documentadas:** ¿existe hoy la relación jefe–empleado en la base? → no: se **propone** `Empleados.JefeID`. ¿Qué pasa si alguien queda como jefe de su propio jefe? → el organigrama rechaza ciclos al crearse.
- **Por qué así:** el árbol se recorre con recursión (sumar ventas por rama) y se sube por los jefes con un bucle. Un dato mal cargado no tumba el reporte: se rechaza al construir.

### feature/19-escena-14-variante · variantes sin dejar de vender

- **Estación:** Descubrimiento → Evaluar y blindar (primeras funciones de aptitud).
- **Lo que pidió el cliente:** vender formatos y ediciones (A4/A3, original/lámina) y, mañana, tallas: prepararse para un catálogo tipo marketplace **sin romper el arte que ya se vende**.
- **Preguntas documentadas:** ¿qué es lo que entra al carrito, el producto o su variante? → la variante; el producto es la idea (glosario). ¿Qué pasa con los pedidos 1–200 y los ids de producto que ya circulan? → la **variante única hereda el id del producto**: nada existente cambia ni un número (DC7).
- **Por qué así:** antes de tocar nada se escribieron 14 pruebas de **caracterización** con los números reales del demo (DC9). Después del cambio, ninguna expectativa cambió. Una prueba nueva («ninguna variante huérfana») atrapó un error real de la primera versión (lienzo #23).
- **Descartado:** columna `Talla` en Productos; `ProductoModa : Producto`; dos modelos separados para arte y moda.

### feature/20-architecture-md · el folleto

- **Estación:** Arquitectura (el anexo I del plan: ARCHITECTURE.md).
- **Por qué:** el plan exige que alguien del equipo del cliente **que no participó** sepa dónde iría un cambio y qué riesgo lo vigila. Se escribió con propósito, qué **no** es, decisiones DC1–DC10 con sus descartes, riesgos R1–R9 y funciones de aptitud con su estado real.
- **Preguntas documentadas:** ¿y si Musa quiere ser una red social de artistas? → no es más comercio: protege personas y autoría, no dinero; se diseñaría **al lado** (DC11–DC13, G1–G5). Al revisar dependencias apareció una deuda: el dominio escribía en la consola (**R1**).

### feature/21-nucleo-limpio-r1 · pagar la deuda R1

- **Estación:** Evaluar y blindar.
- **Qué necesitaba el negocio:** que las reglas no dependan de cómo se avisa (consola hoy, correo o WhatsApp mañana). Si el aviso real cambia, las reglas no deberían tocarse.
- **Por qué así:** primero una prueba que **registra la deuda** (núcleo limpio, con R1 como excepción conocida); después el cambio que la paga (puertos de correo y WhatsApp en el dominio, adaptadores de consola afuera). La deuda conocida queda vacía y la prueba vigila que no vuelva (DC14).

### feature/22-escena-15-ente-externo · un ente externo que no controlamos

- **Estación:** Integrar y desplegar (en pequeño) + Auditoría de riesgos.
- **Lo que pasó:** al preparar la escena, el proveedor de países (REST Countries) **retiró su v3.1** y la v5 exige cuenta. El riesgo **R12 ocurrió de verdad** y la escena lo usa.
- **Preguntas documentadas:** ¿qué tan crítico es este dato? → los países casi no cambian: se **importan** como datos de referencia y el proveedor externo es respaldo (DC17). ¿Qué pasa si el proveedor se cae, tarda o cambia su formato? → cada caso es una respuesta controlada, nunca una excepción en la cara del cliente. ¿Qué datos personales salen a terceros? → **R14**: solo los mínimos, nunca a una API de práctica.
- **Por qué así:** un puerto en **nuestro** idioma y un adaptador **anticorrupción** que traduce el modelo del proveedor (DC15); la resiliencia vive en el borde (tiempo de espera, reintentos con espera creciente, circuit breaker), con reintentos solo en lecturas (DC16).
- **Descartado:** usar los DTO del proveedor en el dominio (dependencia de un proveedor).

### feature/23-escena-16-dinero · dinero con moneda

- **Estación:** Descubrimiento → Evaluar y blindar.
- **Qué necesitaba el negocio:** vender en más de un país sin sumar pesos chilenos con dólares.
- **Preguntas documentadas:** **G6 · ¿en qué moneda están los precios de Musa?** Los CSV no lo dicen → supuesto provisional USD, escrito en **un solo lugar**. ¿Qué pasa si se suman monedas distintas? → es un bug: lanza. ¿Y si alguien agrega a un pedido una variante en otra moneda? → es una regla de negocio: el pedido la rechaza con `Resultado`.
- **Por qué así:** primero se fijaron los tres lugares donde un monto sin moneda se volvería un error (el aviso al cliente, Lealtad, Analítica). Lealtad **no regala puntos** sin tipo de cambio; Analítica separa totales por moneda. Abre **R15**: los umbrales siguen en moneda implícita.
- **Descartado:** `decimal` con una columna de moneda al lado; convertir con un tipo de cambio fijo en el código.

### feature/24-escena-17-vendedor-uno · Musa, vendedor #1

- **Estación:** Intención (el salto de modelo de negocio) → Arquitectura.
- **Qué necesitaba el negocio:** pasar de **tienda** (un vendedor) a **plataforma** (galerías que venden, Musa cobra comisión) sin reescribir el pedido.
- **Preguntas documentadas:** **G7 · ¿quién absorbe el descuento por tipo de cliente: Musa o el vendedor?** → provisional: Musa; la comisión se calcula antes del descuento. ¿El cliente paga un pedido o uno por vendedor? → uno; cada vendedor ve su **sub-pedido**. Abre **R16** (pedidos sin sucursal) y **R17** (el estado es del pedido entero).
- **Por qué así:** Musa es el vendedor #1 y todo lo existente le pertenece: el pedido de siempre tiene un solo sub-pedido (DC19). Invariantes: la suma de los sub-pedidos es el subtotal; comisión + liquidación = subtotal, también con redondeo; un vendedor solo ve lo suyo.
- **Descartado:** un pedido separado por vendedor (el cliente pagaría N veces); `if (vendedor == Musa)`; una plataforma nueva aparte.

### feature/25-escena-18-ejemplar · una obra única nunca se vende dos veces

- **Estación:** Evaluar y blindar (una invariante que bloquea el despliegue).
- **Qué necesitaba el negocio:** vender piezas únicas y ediciones numeradas (la foto 3/5, el original) sin vender la misma obra a dos personas.
- **Preguntas documentadas:** ¿«stock 1» basta? → no: con 200 compradores a la vez, leer y luego escribir vende la obra varias veces (la escena lo muestra). ¿Cuánto tiempo se aparta mientras el cliente paga? → 15 minutos, salvo que se confirme la venta. Cierra **R3** para ejemplares.
- **Por qué así:** el ejemplar es la unidad física; la **reserva es atómica** (en SQL, un `UPDATE` condicional) y si el pedido lo rechaza, la reserva se libera (compensación) (DC20).

### feature/26-evolucion-distribuida · hacia lo distribuido

- **Estación:** Medir y cerrar → vuelve a Intención con datos («¿evolucionamos o rearquitectamos?»).
- **Por qué:** antes de prometer un broker, escribir **qué deja de ser cierto fuera del proceso**: los eventos llegan al menos una vez (duplicados), el orden solo existe por partición, guardar y publicar ya no fallan juntos, el contrato es el JSON y no el tipo C#.
- **Preguntas documentadas:** se verificó en el código que los cuatro receptores repiten su efecto con un evento duplicado (**R18**); también R19 (fallas que se pierden), R20 (eventos sin identidad) y R21 (canal sin límite). Propuestas DC21–DC25 y la **escalera del broker**: no saltar a Kafka por currículum.

### feature/27-escena-19-creador · el creador, sin inventarlo

- **Estación:** Descubrimiento (glosario) → Evaluar y blindar.
- **Qué necesitaba el negocio:** saber quién hizo cada obra (artista, autor, marca, editorial) para la plataforma y una futura comunidad.
- **Preguntas documentadas:** **G1** ¿Cuenta, Cliente, Artista y Vendedor son una entidad o varias? → provisional: cuenta con roles; un creador no es una cuenta. **G2** ¿Gombrich (autor), Marni (marca) y un ilustrador son lo mismo? → provisional: sí, `Creador`; el rol vive en la autoría. **G8** ¿«Botero - Obra Completa» trata sobre Botero o es de Botero? → abierta; no se carga.
- **Por qué así:** las autorías son **datos revisados a mano**, nunca extraídos de los nombres: partir por el guion registraría «Obra Completa» como autor. Lo que no se sabe queda sin registrar (DC26).

### feature/28-escena-20-idempotencia · un evento repetido, un solo efecto

- **Estación:** Evaluar y blindar.
- **Qué necesitaba el negocio:** que un aviso duplicado no descuente el stock dos veces ni cuente dos ventas. Con un broker, los duplicados son normales.
- **Pregunta documentada:** **R18**: sin protección, el mismo hecho dos veces descontaba el stock dos veces (18 → 14).
- **Por qué así:** cada evento tiene identidad (`EventoId`) y cada receptor recuerda lo que ya procesó (bandeja de entrada). Si el receptor falla, el id se olvida para reintentar (DC21 en parte, DC22).

### feature/29-escena-21-pedido-en-linea · pedidos en línea

- **Estación:** Descubrimiento (restricción de datos) → Evaluar y blindar.
- **Qué necesitaba el negocio:** vender en línea, sin sucursal ni empleado, **sin que esos pedidos desaparezcan de los reportes**.
- **Preguntas documentadas:** **R16**: `SucursalID` y `EmpleadoID` son obligatorios en la base. ¿Inventamos un «empleado web»? → no: datos falsos. El riesgo real estaba en los **reportes**: un `INNER JOIN` pierde los pedidos en línea **sin dar ningún error** (la escena lo muestra).
- **Por qué así:** sucursal y empleado pasan a opcionales con la regla «**los dos o ninguno**» (mostrador o en línea); los reportes usan `LEFT JOIN` con una fila «En línea» (DC27).

### feature/30-escena-22-curacion · curación como proyección

- **Estación:** Tamaño justo («¿esto necesita escribir en el producto?»).
- **Qué necesitaba el negocio:** «más vendidos», tendencias y colecciones curadas (con autor, fechas y, si es patrocinada, etiqueta).
- **Por qué así:** la curación **solo lee**: escucha las ventas y calcula su vista; si se pierde, se reconstruye desde los pedidos. Nada de columnas `EsBestseller` en Productos. Lo patrocinado **se etiqueta** y no se mezcla con «más vendidos» (confianza del comprador) (DC28).

### feature/31-escena-23-negociacion · negociar precios

- **Estación:** Spec de una página (una célula nueva con sus reglas y lo que no hace).
- **Qué necesitaba el negocio:** que el comprador pueda ofertar y el vendedor contraofertar, con un piso que el comprador nunca ve.
- **Preguntas documentadas:** **G9** ¿el piso es por variante o por negociación? ¿quién lo define en una galería? → provisional: por negociación, lo define el vendedor.
- **Por qué así:** la negociación es una célula aparte: turnos, no retroceder, tope de rondas (**el sistema corta**, no el comprador), vencimiento de 24 h, y el piso se valida pero **nunca se expone** (una prueba por reflexión lo vigila). Comprar a precio de lista es una negociación de cero rondas (DC29).

### feature/32-escena-24-liquidaciones · pagarle a los vendedores

- **Estación:** Evaluar y blindar + la regla del plan **«el modelo propone, el sistema valida, el humano firma»**.
- **Qué necesitaba el negocio:** pagarle a cada galería lo suyo, menos la comisión, **sin pagar dos veces y sin pagar sin firma**. Mueve dinero de terceros: carga crítica.
- **Por qué así:** el sistema propone (solo lo despachado, solo lo del vendedor); una **persona firma** («sistema» no cuenta); aprobar y encolar la orden son un solo paso; el pago ocurre en una **vuelta posterior** con una clave de idempotencia estable; tras 3 fallas, mensajes muertos; el libro mayor **solo agrega** (un error se corrige con un reverso) (DC30).
- **◇ Preguntas:** ¿qué pasa si la pasarela transfiere y no responde? → la trampa del pago doble; con la clave, el reintento no paga dos veces.

---

## Fase B · Mensajería confiable (v0.4)

Con la plataforma en camino, el riesgo pasó del modelo a la **comunicación**: que nada se pierda y nada se haga dos veces.

### feature/33-escena-25-sub-pedido · cada vendedor despacha lo suyo

- **Estación:** Evaluar y blindar.
- **Qué necesitaba el negocio:** que una galería pueda enviar su parte sin esperar a Musa, y liquidarla cuando sale lo suyo (**R17**).
- **Preguntas documentadas:** **G10** si ya salió una parte, ¿se puede cancelar el resto? ¿quién devuelve el dinero y quién absorbe el envío? → abierta: no se cancela un pedido enviado en parte.
- **Por qué así:** estado por sub-pedido; el pedido pasa a Enviado con la última parte; `PedidoEnviado` **conserva su significado** y lo parcial se avisa con un hecho **nuevo**, `SubPedidoEnviado` (DC31). Cambiar el significado de un evento existente rompería a quien ya lo escucha (inventario descontaría de más).

### feature/34-escena-26-umbrales · umbrales con moneda

- **Estación:** Descubrimiento.
- **Qué necesitaba el negocio:** que «envío gratis desde $2,000» o «descuento corporativo desde $500» no se compare en la moneda equivocada (**R15**).
- **Preguntas documentadas:** **G11** ¿quién define los umbrales y tarifas en cada moneda o país, y cada cuánto se revisan? → abierta: solo existen en USD; otra moneda **falla con nombre**.
- **Por qué así:** un umbral es un monto **por moneda** definido por una persona; un porcentaje no tiene moneda (DC32). Convertir al tipo de cambio del día daría umbrales que oscilan y con centavos.

### feature/35-escena-27-bandeja-de-salida · ninguna hormona se pierde

- **Estación:** Integrar y desplegar (preparación) + Evaluar y blindar.
- **Qué necesitaba el negocio:** que si se guarda un pedido, su aviso salga **sí o sí**, aunque el bus falle en ese instante (**R4**).
- **Por qué así:** el pedido y sus hechos se guardan **juntos**; un relevo los publica después, en orden, reintenta y tras 3 intentos los manda a mensajes muertos. «Al menos una vez» + bandeja de entrada = **un solo efecto** (DC23).
- **Descartado:** guardar y luego publicar (doble escritura); transacciones distribuidas.

### feature/36-escena-28-mensajes-muertos · lo que falla queda a la vista

- **Estación:** Integrar y desplegar («el equipo del cliente sabe leer las trazas y las alertas»).
- **Qué necesitaba el negocio:** que un receptor que falla no pierda el evento en silencio (**R19**) y que una persona pueda reintentarlo cuando se arregle.
- **Por qué así:** reintentos con espera creciente por receptor; lo que se rinde queda como **mensaje muerto solo para ese receptor**, con el evento entero y el motivo; reintentar es una **acción humana** (DC33).

### feature/37-escena-29-acuerdo-unico · un precio acordado se usa una vez

- **Estación:** Evaluar y blindar.
- **Qué necesitaba el negocio:** que un precio negociado no se use en dos pedidos.
- **Preguntas documentadas:** **G12** si un pedido con precio acordado se cancela, ¿el cliente recupera ese precio? → provisional: sí, mientras no venza.
- **Por qué así:** el uso único vive **fuera** de la célula (el pedido no ve los demás pedidos): un registro atómico toma el acuerdo, compensa si el pedido lo rechaza y lo libera al cancelar (DC34).

### feature/38-escena-30-rabbitmq · un broker de verdad

- **Estación:** Integrar y desplegar.
- **Qué necesitaba el negocio:** que los receptores puedan vivir fuera del proceso del demo. **Recién ahora**, con sobre, idempotencia, bandeja de salida y mensajes muertos resueltos, se justifica un broker (escalera DC24).
- **Por qué así:** primero se escribió el **contrato del bus** (5 pruebas: sobre, abanico, duplicado, pasajero, venenoso) contra el bus en memoria; RabbitMQ entra como **otro adaptador** que pasa las mismas pruebas (DC35).
- **Descartado:** Service Bus primero (necesita cuenta en la nube); confiar en el contador de entregas del broker (no llegó en las pruebas).

### feature/39-escena-31-pieza-unica · negociar una pieza única

- **Estación:** Evaluar y blindar.
- **Preguntas documentadas:** **G13** ¿aceptar una oferta sobre una obra única la aparta para ese comprador? ¿por cuánto tiempo? → provisional: sí, lo que dura el acuerdo (24 h).
- **Por qué así:** **negociar no aparta; aceptar sí**, y en ese orden: primero se aparta la obra y luego se acepta. Si ya no está, no se acepta y la negociación sigue abierta. Apartar al abrir la negociación regalaría exclusividad por una oferta baja; aceptar y luego apartar prometería algo ya vendido (DC36).

---

## Fase B · Distribuido sin caos (v0.5)

### feature/40-escena-32-proceso-aparte · Notificaciones en su propio proceso

- **Estación:** Integrar y desplegar.
- **Por qué así:** mudar una célula, no reescribirla: Notificaciones corre en su propio proceso con el **mismo nombre de receptor**, así que comparte la cola y el broker reparte. El relevo de la bandeja de salida corre solo cada 5 s (DC37).
- **◇ Preguntas:** ¿quién vacía la bandeja si nadie crea pedidos? → el relevo periódico.

### feature/41-escena-33-contrato · el contrato de las hormonas

- **Estación:** Arquitectura («una decisión que no está escrita no existe»).
- **Qué necesitaba el negocio:** que otro equipo, u otro lenguaje, pueda leer los hechos de Musa, y que los mensajes de ayer se sigan entendiendo mañana.
- **Por qué así:** antes de cambiar, se **grabaron** los mensajes tal como salían (v0, con defectos como `Item1`/`Item2`); después, un contrato v1 escrito campo por campo, documentado en AsyncAPI, y un lector tolerante que entiende v0 y v1 (DC25).

### feature/42-escena-34-fallas-permanentes · lo permanente no se reintenta

- **Estación:** Evaluar y blindar.
- **Qué necesitaba el negocio:** no gastar reintentos (ni alertas) en algo que nunca va a funcionar, como avisar a un cliente que no existe.
- **Por qué así:** quien conoce el dominio dice qué pasó (`FallaPermanente`); la política decide qué hacer. Clasificar por tipo de excepción del runtime sería ambiguo (DC38).

### feature/43-escena-35-bandeja-compartida · varias instancias, un efecto

- **Estación:** Integrar y desplegar (escalar).
- **Qué necesitaba el negocio:** correr dos instancias de Notificaciones sin avisar dos veces.
- **Por qué así:** la bandeja de entrada pasa a SQL Server, con el `INSERT` como árbitro (clave primaria). Es la **primera escritura** del demo, en su propia tabla y conexión, nunca en la base de Musa (DC39).

### feature/44-escena-36-solo-el-contrato · depender solo del contrato

- **Estación:** Integrar y desplegar (ley de Conway: fronteras pensando en quién mantiene).
- **Por qué así:** lo que se comparte entre procesos es el **contrato** (`Musa.Contratos`) y la infraestructura sin dominio (`Musa.Plataforma`); Notificaciones tiene su propio modelo y no referencia el demo. Una prueba vigila las referencias (DC40).
- **Descartado:** referenciar el monolito «para reusar una clase»; una biblioteca «Común» con todo.

### feature/45-escena-37-fila-por-receptor · un receptor lento no detiene a los demás

- **Estación:** Evaluar y blindar.
- **Por qué así:** cada receptor atiende su propia fila en orden; un reintento con espera atrasa solo a su receptor. El orden se garantiza por receptor, no entre receptores (DC41). Medido: Analítica termina en menos de 1 s mientras Facturación espera 2 s.

### feature/46-escena-38-puertos · los puertos del lado de quien los usa

- **Estación:** Arquitectura (cerrar **R2**).
- **Por qué así:** las 9 interfaces salen de `Datos/` a `Puertos/`; `Datos/` solo implementa. Solo cambiaron líneas `using`. Una prueba vigila que ningún consumidor vuelva a depender de `Datos/` (DC42).

### feature/47-escena-39-capacidades · el envío por capacidades

- **Estación:** Descubrimiento → Arquitectura (cerrar **R6**).
- **Qué necesitaba el negocio:** agregar una categoría nueva (frágil o no) sin tocar las reglas de envío.
- **Por qué así:** las reglas preguntan «¿es frágil?», y qué categoría lo es pasa a ser un **dato** (DC43). Hoy, los mismos ids en un solo lugar; mañana, una tabla.
- **Descartado:** `bool EsFragil` en Producto (cambia el catálogo de 9 tablas); capacidades por producto (no hay datos para eso).

---

## v1.0 · La versión que se muestra

### feature/48-escena-40-service-bus · un broker gestionado (Azure)

- **Estación:** Integrar y desplegar + «¿comprar o construir?»: un broker gestionado se **compra**.
- **Por qué así:** en un proyecto aparte (nadie carga el SDK de Azure si no lo usa), probado con el **emulador oficial** con el mismo contrato del bus; la cadena real nunca entra al código (secretos o variable de entorno) (DC44).

### feature/49-mapa-mental · el mapa mental

- **Estación:** Medir y cerrar (presentar para que se entienda).
- **Por qué:** 40 escenas no se recuerdan en lista. Seis niveles, de la forma de pensar a lo concreto, y un camino de estudio.

### feature/50-escena-42-observabilidad · seguir un pedido de punta a punta

- **Estación:** Integrar y desplegar («¿qué observamos en producción?», «¿cuánto cuesta observar?»).
- **Qué necesitaba el negocio:** responder «¿qué pasó con el pedido 205?» a través de procesos y brokers (**R20**).
- **Por qué así:** trazas estándar (`traceparent` W3C) en cada transporte, guardadas con cada hecho de la bandeja de salida; sin paquetes nuevos y **sin costo si nadie escucha** (DC46). El exportador (OpenTelemetry) queda para cuando se decida dónde mirar.

### feature/51-escena-41-sqs-elasticmq · Amazon SQS, sin cuenta

- **Estación:** Integrar y desplegar + evitar la **dependencia de un proveedor**.
- **Por qué así:** la misma pregunta que Service Bus, otra nube: se construyó **en paralelo** desde la escena 39 y al integrarse chocó con Service Bus y la observabilidad; se resolvió conservando los dos lados. ElasticMQ permite probar sin cuenta (DC45).

### feature/52-sqs-localstack y feature/53-sqs-aws · el mismo contrato contra LocalStack y AWS

- **Estación:** Integrar y desplegar con privilegio mínimo.
- **Por qué así:** las pruebas se saltan sin token o sin `MUSA_PRUEBAS_AWS=1`; las credenciales **nunca** pasan por el código; cada prueba borra lo que creó (puede costar dinero). La prueba de limpieza descubrió un error real (liberar el bus dos veces fallaba).

### feature/54-pendientes · lo que falta

- **Estación:** Medir y cerrar → el siguiente alcance vuelve a Intención.
- **Lo que decide el negocio (no el código):** G6 (moneda), G7 (quién absorbe el descuento), G9–G13 (piso, cancelaciones parciales, umbrales por moneda, precio acordado al cancelar, apartar al aceptar), R9 (el óleo con stock 399) y G1–G5 (¿Musa es tienda, plataforma o comunidad?).
- **Lo técnico abierto:** SQS sin `traceparent`, sin exportador de trazas, la bandeja y el efecto en la misma transacción, dos Notificaciones conviviendo, orden estricto en SQS.

### feature/55-guia-de-construccion · cómo se construyó

- **Estación:** Medir y cerrar (contar el proyecto en 5 minutos).
- **Por qué:** la historia del repositorio **es** el argumento de venta: cada requerimiento agregó piezas y ajustó pocas, y las pruebas de antes siguieron en verde.

---

## Las preguntas abiertas, en una tabla

| # | Pregunta para el cliente | Supuesto de hoy | Rama donde nació |
|---|---|---|---|
| R9 | El óleo «original» con stock 399, ¿es un error? | Se copia tal cual | 02 · puertos |
| G1 | ¿Cuenta, Cliente, Artista y Vendedor son uno o varios? | Cuenta con roles | 20 → 27 |
| G2 | ¿Autor, marca e ilustrador son el mismo concepto? | Sí: `Creador` | 20 → 27 |
| G3 | ¿«Sin IA» lo declara el artista, un sistema o la comunidad? | Procedencia con revisión humana | 20 |
| G4 | ¿El fan art es obra derivada? ¿Se puede vender? | Relación «inspirada en» | 20 |
| G5 | «Colección» significa tres cosas | Un nombre por contexto | 20 |
| G6 | ¿En qué moneda están los precios? | USD | 23 |
| G7 | ¿Quién absorbe el descuento? | Musa | 24 |
| G8 | ¿«Trata sobre» es una relación del catálogo? | No se carga | 27 |
| G9 | ¿Piso por variante o por negociación? ¿Quién lo define? | Por negociación, el vendedor | 31 |
| G10 | ¿Se cancela el resto de un pedido enviado en parte? | No | 33 |
| G11 | ¿Quién define umbrales y tarifas por moneda? | Solo USD | 34 |
| G12 | ¿Se recupera el precio acordado al cancelar? | Sí, si no venció | 37 |
| G13 | ¿Aceptar una oferta aparta la obra? ¿Cuánto tiempo? | Sí, 24 h | 39 |
