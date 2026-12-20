# Musa, rama por rama: los conceptos técnicos

> Para cada rama de MusaEvolutivo: qué conceptos de C#, .NET y arquitectura se implementaron, dónde viven, qué prueba los vigila y **por qué el negocio tomó esa decisión**.
> El documento hermano (`negocio-por-rama`) cuenta la conversación de negocio y las preguntas abiertas. Los códigos DC, R y G remiten a `ARCHITECTURE.md` y `docs/evolucion.md` de MusaEvolutivo.

## La línea de tiempo en una tabla

| Versión | Ramas | El salto técnico |
|---|---|---|
| v0.1 | 00–04 | Raíz de composición · célula con membrana · puertos y adaptadores · bus en memoria · caso de uso |
| v0.2 | 05–16 | Los 11 conceptos como escenas: Kay, OOP, interfaz/abstracta, SOLID, DI, async, paralelo, eventos, Rx, acoplamiento, composición |
| v0.3 | 17–32 | Evolución sin reescribir: caracterización antes de cambiar, value objects, concurrencia atómica, idempotencia, proyecciones, outbox para pagos |
| v0.4 | 33–39 | Mensajería confiable: outbox para eventos, DLQ por receptor, operaciones atómicas fuera de la célula, RabbitMQ con contrato de bus |
| v0.5 | 40–47 | Distribuido: Generic Host, contrato explícito (AsyncAPI), fallas permanentes, inbox compartido en SQL, fronteras de ensamblados, puertos del lado del consumidor |
| v1.0 | 48–55 | Azure Service Bus, Amazon SQS (+SNS), trazas W3C con `Activity` |

---

## v0.1 · La fundación

### feature/00-cascaron

| | |
|---|---|
| **Conceptos** | Solución `.slnx` y proyecto de consola .NET 10 · *top-level statements* · `Ui` como única salida (responsabilidad única) · contrato `IEscena` · **raíz de composición** con `Microsoft.Extensions.DependencyInjection` · descubrimiento por **reflexión** (`IsAssignableFrom`) · `ValidateOnBuild` y `ValidateScopes` · un **scope por escena** · cancelación con `Console.CancelKeyPress` + `CancellationTokenSource` · filtro de excepción `when` |
| **Piezas** | `Program.cs`, `Ui.cs`, `Escenas/IEscena.cs`, `Musa.Demo.csproj` |
| **Por qué el negocio lo decidió** | Un demo que se presenta en vivo no puede caerse a mitad de la reunión: si falta un registro, falla **al arrancar**. Agregar una escena no toca `Program` (abierto/cerrado). |
| **Pregunta de entrevista** | ¿Qué es una raíz de composición y por qué debe ser única? → el único lugar que conoce clases concretas; el resto depende de abstracciones. |

### feature/01-membrana-del-dominio

| | |
|---|---|
| **Conceptos** | `readonly record struct Resultado` / `Resultado<T>` (errores de negocio como valores, no excepciones) · `sealed record` posicionales para las tablas maestras (inmutabilidad, igualdad por valor, `with`) · **encapsulamiento**: `private set`, lista privada expuesta como `IReadOnlyList` · **máquina de estados** con guardas · evento local `EventHandler<T>` · **polimorfismo** (`IReglaDescuento`) · **abierto/cerrado** (`DescuentoVip`) · **Liskov** escrito como contrato y violado a propósito (`PromoMalHecha`) · **composición sobre herencia** (`ICargoEnvio` + `CotizadorEnvio`) · **clase abstracta + Template Method** (`Notificador`) · `Interlocked` |
| **Piezas** | `Dominio/Resultado.cs`, `Catalogos.cs`, `Pedido.cs`, `Descuentos.cs`, `Envio.cs`, `Notificador.cs` |
| **Por qué el negocio lo decidió** | Las reglas de Musa deben estar en un solo lugar y no poder saltarse (DC3). La foto del precio (DC5) protege la historia: el pedido de ayer no cambia si hoy sube el óleo. |
| **Pregunta de entrevista** | ¿Interfaz o clase abstracta? → interfaz cuando se comparte una capacidad; abstracta cuando se comparte un esqueleto con código y estado. |

### feature/02-puertos-y-adaptadores

| | |
|---|---|
| **Conceptos** | **Segregación de interfaces** (`ILectorCatalogo` solo lee; `IRepositorioPedidos` solo guarda) · **inversión de dependencias** · **puertos y adaptadores** (arquitectura hexagonal) · adaptador en memoria con latencia simulada (`Task.Delay` + `CancellationToken`) · método genérico `Leer<T>` · `ConcurrentDictionary` e `Interlocked.Increment` · ADO.NET asíncrono con `Microsoft.Data.SqlClient` (`await using`, `ExecuteReaderAsync`, `ReadAsync`, pool de conexiones) · `Func<SqlDataReader, T>` como estrategia de mapeo · selección de adaptador por variable de entorno en la raíz de composición |
| **Piezas** | `Datos/Contratos.cs`, `CatalogoEnMemoria.cs`, `PedidosEnMemoria.cs`, `CatalogoSqlServer.cs`; `Program.cs` (`MUSA_CONN`) |
| **Por qué el negocio lo decidió** | La base del cliente no se toca: datos reales en memoria por defecto y SQL Server **solo lectura** cuando el cliente quiere verlo en vivo (DC2). Filtrar la basura (`'string'`) en el borde protege al dominio. |
| **Pregunta de entrevista** | ¿Dónde vive un puerto? → con quien lo usa (aquí todavía en `Datos/`: es la deuda R2, pagada en la escena 38). |

### feature/03-hormonas

| | |
|---|---|
| **Conceptos** | Eventos de integración como `record` inmutables (`PedidoCreado`, `PedidoEnviado`) · **bus en memoria** con `System.Threading.Channels` (productor/consumidor) · publicar sin esperar · receptores (Inventario, Notificaciones, Lealtad) suscritos en la raíz de composición · aislamiento de fallas por receptor |
| **Piezas** | `Mensajeria/Bus.cs`, `Mensajeria/Receptores.cs` |
| **Por qué el negocio lo decidió** | Áreas que reaccionan a una venta sin que Ventas las conozca; agregar un área no toca Ventas. Un `event` de C# acoplaría y bloquearía (DC4). |
| **Pregunta de entrevista** | ¿Evento de dominio o de integración? → el `event` de `Pedido` es local y síncrono; la hormona cruza módulos y es asíncrona. |

### feature/04-caso-de-uso · v0.1

| | |
|---|---|
| **Conceptos** | **Caso de uso / servicio de aplicación** (`ServicioPedidos`): orquestar sin calcular · lecturas en paralelo con `Task.WhenAll` · dependencia solo de abstracciones · `Resultado` de punta a punta · publicar después de guardar |
| **Piezas** | `Aplicacion/ServicioPedidos.cs` |
| **Por qué el negocio lo decidió** | Un flujo completo mostrable; cada pieza se cambia o se prueba sola. La regla nueva va en la célula, no aquí. |

---

## v0.2 · Los 11 conceptos (una escena por rama)

| Rama | Conceptos en código | Detalle técnico clave |
|---|---|---|
| 05 · escena 1 | Alan Kay: estado protegido, mensajes, **late binding** | El mismo mensaje a canales distintos se resuelve en tiempo de ejecución |
| 06 · escena 2 | Encapsulamiento, herencia, polimorfismo, abstracción | El descuento como ejemplo de los cuatro pilares (bloc: $45.98) |
| 07 · escena 3 | Interfaz (capacidad) vs. abstracta (esqueleto) | `IReglaDescuento` contra `Notificador` |
| 08 · escena 4 | SOLID completo | VIP sin tocar nada (OCP); `PromoMalHecha` rompe LSP y la membrana lo frena |
| 09 · escena 5 | DI y lifetimes **Singleton / Scoped / Transient** | Ids de instancia impresos para ver cuántas veces se crea cada uno; `ValidateScopes` |
| 10 · escena 6 | `async/await`, `Task.WhenAll`, `CancellationToken` | Lecturas concurrentes de E/S: el tiempo total ≈ la más lenta, no la suma |
| 11 · escena 7 | Asíncrono (E/S) vs. paralelo (CPU) | `Parallel.For` para cálculo; `Task.Run` no acelera la E/S |
| 12 · escena 8 | `event`, delegados y bus | Ventas publica; Inventario y Notificaciones reaccionan sin conocerse (pedido: $873.97) |
| 13 · escena 9 | **Rx.NET**: `IObservable<T>`, `Where`, `Buffer`, `Scan`, `Throttle` | Ventas en vivo como flujo; buscador que espera a que dejes de teclear (paquete `System.Reactive`) |
| 14 · escena 10 | Bajo acoplamiento, alta cohesión | Lealtad llega con una clase y una línea de registro |
| 15 · escena 11 | Composición sobre herencia | El envío armado con piezas: $206.50 / $15.00 / $64.50 |
| 16 · README | Documentación de uso | Cómo correr cada escena · **v0.2** |

**Por qué el negocio lo decidió:** un cliente pragmático compra evidencia. Cada escena imprime números reales que después se volvieron las primeras pruebas de caracterización.

---

## v0.3 · De tienda a plataforma

### feature/17-escena-12-subdivision

- **Conceptos:** glosario como código (lenguaje ubicuo) · **datos de referencia** en vez de `if` (DC6) · **foto** del destino en el pedido (`SubdivisionEnvioId`) · campos opcionales **al final** de un evento (evolución compatible) · receptor nuevo (`AnaliticaVentas`).
- **Por qué:** «estado» era ambiguo; la venta se cuenta a donde se envía y eso no debe cambiar si el cliente se muda.

### feature/18-escena-13-organigrama

- **Conceptos:** **árbol** y **recursión** (sumar ventas por rama) · bucle `while` para subir por los jefes · **detección de ciclos** en el constructor (invariante de construcción) · relación propuesta `Empleados.JefeID`.
- **Por qué:** un dato mal cargado (A jefe de B, B jefe de A) se rechaza al construir, no cuelga el reporte.

### feature/19-escena-14-variante

- **Conceptos:** **pruebas de caracterización** con xUnit antes del cambio (DC9) · nuevo proyecto `Musa.Demo.Tests` · **expandir y contraer** · variante única que hereda el id (compatibilidad hacia atrás) · sobrecarga `AgregarLinea(Producto)` que traduce a `AgregarLinea(Variante)` · **lector tolerante** de eventos (`Variantes` opcional) · puerto nuevo `ILectorVariantes` sin tocar `ILectorCatalogo` (ISP).
- **Funciones de aptitud:** `ComportamientoActualTests` (14) y `VarianteTests` (8, incluida «ninguna variante huérfana»).
- **Por qué:** vender formatos sin romper lo que ya se vende; DC7.

### feature/20-architecture-md

- **Conceptos:** ARCHITECTURE.md (anexo I del plan) · registro de decisiones con descartes · riesgos con respuesta · funciones de aptitud con estado real · diseño de contextos para la red social (puente único `Obra` ↔ `Producto`).
- **Por qué:** que alguien nuevo sepa dónde va un cambio sin leer el código.

### feature/21-nucleo-limpio-r1

- **Conceptos:** **prueba de arquitectura** sobre firmas **e IL** (lee las referencias del cuerpo de los métodos) · deuda conocida registrada y prueba que avisa cuando se paga · **puertos en el dominio** (`IPasarelaEmail`, `IPasarelaWhatsApp`) y **adaptadores** en `Salida/` · Template Method intacto.
- **Función de aptitud:** `NucleoLimpioTests`, `NotificadorTests`.
- **Por qué:** las reglas no deben depender de cómo se avisa (DC14, cierra R1).

### feature/22-escena-15-ente-externo

- **Conceptos:** **capa anticorrupción** · DTO del proveedor confinado al adaptador · `IHttpClientFactory` + `AddStandardResilienceHandler` (tiempo de espera, reintentos con backoff, **circuit breaker**) · reintentos solo en lecturas · **decorador** con respaldo (`PaisesConRespaldo`) · **contratos grabados** (pruebas sin red) · lector tolerante · datos de referencia importados.
- **Funciones de aptitud:** `EnteExternoTests` (contrato grabado; caído, lento, 503, JSON roto y forma desconocida son `Resultado`).
- **Por qué:** el proveedor cambió de verdad (R12); un ente externo no puede romper Musa (DC15–DC17).

### feature/23-escena-16-dinero

- **Conceptos:** **value object** `Dinero` (monto + moneda ISO 4217) · sumar monedas distintas **lanza** (bug) vs. la membrana **rechaza** (regla) · moneda como foto del pedido · receptores tolerantes a eventos sin moneda.
- **Función de aptitud:** `DineroTests` («nunca se suman monedas distintas»).
- **Por qué:** vender en varios países sin mezclar monedas (DC18, cierra R7; G6 provisional).

### feature/24-escena-17-vendedor-uno

- **Conceptos:** cambio de modelo con **caso más simple** (Musa = vendedor #1 por defecto) · campos opcionales al final (`VendedorId`) · **vista** agrupada (`SubPedidos`, `SubPedidoDe`) · comisión y liquidación con redondeo · FK validada en código.
- **Funciones de aptitud:** `VendedorTests` (la suma cuadra al centavo; aislamiento por vendedor).
- **Por qué:** pasar de tienda a plataforma sin reescribir el pedido (DC19).

### feature/25-escena-18-ejemplar

- **Conceptos:** **concurrencia**: *compare-and-set* (en SQL, `UPDATE … WHERE` + `@@ROWCOUNT = 1`) · reserva con **vencimiento** (`TimeProvider` y un reloj manual para probar) · **compensación** (saga pequeña) · carreras con 2, 50 y 200 compradores.
- **Función de aptitud:** `EjemplarTests` («0 dobles ventas»).
- **Por qué:** una obra única nunca se vende dos veces (DC20, mitiga R3).

### feature/26-evolucion-distribuida

- **Conceptos:** semántica **al menos una vez**, orden por partición, **doble escritura**, contrato en el cable, DLQ · escalera del broker (DC24) · propuestas DC21–DC25 · riesgos R18–R21.
- **Por qué:** escribir antes de construir qué deja de ser cierto fuera del proceso.

### feature/27-escena-19-creador

- **Conceptos:** relación **muchos a muchos con rol** (`Autoria(producto, creador, rol)`) · datos revisados, nunca inferidos · ausencia explícita (vacío, no inventado) · FK en código.
- **Por qué:** saber quién hizo cada obra sin inventarlo (DC26; G1, G2 provisionales; G8 abierta).

### feature/28-escena-20-idempotencia

- **Conceptos:** **receptor idempotente** · `IHormona` con `EventoId` (identidad ≠ contenido) · **bandeja de entrada** por receptor, atómica · olvidar el id si el receptor falla (para reintentar) · 100 entregas simultáneas.
- **Función de aptitud:** `IdempotenciaTests`.
- **Por qué:** un duplicado no descuenta el stock dos veces (DC22, cierra R18).

### feature/29-escena-21-pedido-en-linea

- **Conceptos:** `int?` con invariante «los dos o ninguno» (lanza en el constructor como un `CHECK`; `Resultado` en el servicio) · **`LEFT JOIN`** con fila «En línea» vs. `INNER JOIN` que pierde filas en silencio.
- **Función de aptitud:** `PedidoEnLineaTests` («ningún pedido desaparece de un reporte»).
- **Por qué:** vender en línea sin datos falsos ni reportes incompletos (DC27, cierra R16).

### feature/30-escena-22-curacion

- **Conceptos:** **proyección** (CQRS ligero): vista calculada desde eventos, desechable y **reconstruible** · módulo de solo lectura con prueba de arquitectura sobre IL · colecciones como IDs + fechas · etiqueta de patrocinio.
- **Función de aptitud:** `CuracionTests` (reconstruida = en vivo; un duplicado no infla).
- **Por qué:** recomendar sin escribir en el producto (DC28).

### feature/31-escena-23-negociacion

- **Conceptos:** **célula nueva** con máquina de estados (Abierta/Aceptada/Rechazada/Cerrada) · turnos, monotonía, tope de rondas, vencimiento · **información oculta** (el piso se valida y nunca se expone; prueba por reflexión) · `AcuerdoDePrecio` como foto en el pedido (`NegociacionId`).
- **Función de aptitud:** `NegociacionTests`.
- **Por qué:** negociar con reglas, sin revelar el piso (DC29; G9).

### feature/32-escena-24-liquidaciones

- **Conceptos:** **bandeja de salida** para pagos (aprobar y encolar en un paso) · **clave de idempotencia** ante la pasarela · pago en una vuelta posterior · reintentos y **mensajes muertos** · **libro mayor de solo agregar** (reversos, nunca `UPDATE`) · aprobación humana obligatoria · pasarela simulada con «transfiere y no responde».
- **Funciones de aptitud:** `LiquidacionTests` («nunca un doble pago», «nada se paga sin firma»).
- **Por qué:** mover dinero de terceros sin pagar dos veces ni sin firma (DC30).

---

## v0.4 · Mensajería confiable

| Rama | Conceptos | Por qué (negocio) | Vigilado por |
|---|---|---|---|
| 33 · escena 25 | Estado por sub-pedido; estado del pedido **derivado**; evento **nuevo** (`SubPedidoEnviado`) en vez de cambiar el significado de uno existente | Cada vendedor despacha lo suyo (DC31, R17) | `EstadoSubPedidoTests` |
| 34 · escena 26 | `Umbral` por moneda; método de interfaz con **cuerpo por defecto** (`IReglaDescuento.Calcular(Dinero)`); constructores públicos sin cambios (`ConUmbral`) | Ningún umbral en la escala equivocada (DC32, R15) | `UmbralesTests` |
| 35 · escena 27 | **Outbox** transaccional para eventos; relevo en orden; 3 intentos → muertos | Ninguna hormona se pierde entre guardar y publicar (DC23, R4) | `BandejaDeSalidaTests` |
| 36 · escena 28 | `PoliticaDeReintentos` con **backoff**; `MensajeMuerto` por receptor; reintento humano vía bandeja de entrada | Lo que falla queda a la vista (DC33, R19) | `MensajesMuertosTests` |
| 37 · escena 29 | Operación **atómica fuera del agregado** (`IRegistroAcuerdos`); compensación; liberar al cancelar | Un precio acordado se usa una vez (DC34; G12) | `AcuerdoUnicoTests` |
| 38 · escena 30 | **RabbitMQ** (`RabbitMQ.Client` 7): exchange topic, colas *quorum*, confirmaciones del publicador, DLX; **contrato del bus** con xUnit + **Testcontainers** | Receptores fuera del proceso, con las mismas garantías (DC35) | `ContratoDelBus` |
| 39 · escena 31 | Orden de operaciones como regla (**apartar → aceptar**); soltar si la célula no acepta; reserva y acuerdo vencen juntos | Una pieza única negociada nunca se promete dos veces (DC36; G13) | `PiezaNegociadaTests` |

---

## v0.5 · Distribuido sin caos

| Rama | Conceptos | Por qué (negocio) | Vigilado por |
|---|---|---|---|
| 40 · escena 32 | **Generic Host** + `BackgroundService`; consumidores en competencia (mismo nombre de receptor); relevo con `PeriodicTimer` | Mudar una célula sin reescribirla (DC37) | `ProcesoRemotoTests`, `RelevoBandejaDeSalidaTests` |
| 41 · escena 33 | **Contrato explícito** (`ContratoHormonas`, camelCase, `Type` + `musa-version`); **AsyncAPI**; grabaciones v0/v1; **lector tolerante** | Que otros lean los hechos de Musa, hoy y mañana (DC25) | `ContratoHormonasTests`, `MensajesViejosTests` |
| 42 · escena 34 | `FallaPermanente`; `PoliticaDeReintentos.EsPermanente`; `Reintenta(ex, intento)` común a los buses | No gastar reintentos en lo imposible (DC38) | `FallasPermanentesTests` |
| 43 · escena 35 | `IBandejaDeEntrada` asíncrona; `BandejaDeEntradaSql` con PK `(Receptor, EventoId)`; error **2627** como árbitro | Varias instancias, un solo efecto (DC39) | `BandejaCompartidaTests` |
| 44 · escena 36 | Ensamblados `Musa.Contratos` y `Musa.Plataforma` (`git mv`); modelo propio en Notificaciones; prueba de **dependencias entre ensamblados** | Depender solo del contrato (DC40) | `DependenciasEntreProcesosTests` |
| 45 · escena 37 | Un `Channel` **por receptor**; la central solo reparte; orden por receptor | Un lento no frena a los demás (DC41) | `FilaPorReceptorTests` |
| 46 · escena 38 | Puertos en `Puertos/` (lado del consumidor); `Datos/` solo implementa | Cierra R2 (DC42) | `PuertosTests` |
| 47 · escena 39 | **Capacidades** (`ContextoEnvio.Tiene(Capacidad.X)`); dato de referencia inyectable | Una categoría nueva no toca reglas (DC43, R6) | `CapacidadesTests` |

---

## v1.0 · Nubes, mapa y observabilidad

| Rama | Conceptos | Por qué (negocio) |
|---|---|---|
| 48 · escena 40 | **Azure Service Bus** (`Azure.Messaging.ServiceBus`): tópico, suscripción por receptor filtrada por `Subject`, `DeliveryCount` y subcola de muertos **nativos**; emulador oficial con Testcontainers; secretos con `dotnet user-secrets` | Un broker gestionado se compra; el adaptador se achica (DC44) |
| 49 · mapa mental | Mermaid `mindmap`; seis niveles de abstracción | Que 40 escenas se puedan estudiar y contar |
| 50 · escena 42 | **`System.Diagnostics.Activity`** (base de OpenTelemetry); `traceparent` W3C en encabezados de RabbitMQ y Service Bus y guardado en la bandeja de salida; `OcurrioEn` opcional | Seguir un pedido de punta a punta sin costo si nadie escucha (DC46, R20) |
| 51 · escena 41 | **Amazon SQS** (+ **SNS** para el abanico, filtro por tipo, entrega cruda); `ApproximateReceiveCount` y visibilidad; **ElasticMQ**; merge con conflictos reales resueltos | Otra nube sin reescribir; evitar la dependencia de un proveedor (DC45) |
| 52 · LocalStack | Prueba condicionada a `LOCALSTACK_AUTH_TOKEN` (`FactConLocalStack`) | Credenciales fuera del código |
| 53 · AWS | `MUSA_PRUEBAS_AWS=1`, cadena estándar de credenciales; limpieza de recursos; **`DisposeAsync` idempotente** (error real descubierto) | Probar contra la nube real sin dejar costo |
| 54 · pendientes | Inventario de deuda: `traceparent` en SQS, exportador OTLP, inbox + efecto en la misma transacción, FIFO | Medir y cerrar con honestidad |
| 55 · guía de construcción | Git como documentación: `--first-parent`, el ritual `test:` → `feat:` | Contar el proyecto en 5 minutos |

---

## Patrones que se repiten (y dónde aparecen por primera vez)

| Patrón | Primera rama | Reaparece en |
|---|---|---|
| Errores de negocio como `Resultado` | 01 | todas |
| Foto en el pedido | 01 (precio) | 12 (destino), 16 (moneda), 23 (acuerdo) |
| Campo opcional **al final** | 17 | 19, 23, 24, 25, 31, 33, 50 |
| Caracterización antes del cambio | 19 | 23, 33–37, 39, 41–42, 46–47, 50 |
| Prueba de arquitectura (IL) | 21 | 30, 32, 36, 38, 44, 46 |
| Operación atómica (compare-and-set) | 25 | 29, 37, 39, 43 |
| Bandeja de salida + idempotencia | 28 / 32 | 35, 36, 40, 42, 43, 50 |
| El mismo contrato contra varios transportes | 38 | 42, 48, 51–53 |
