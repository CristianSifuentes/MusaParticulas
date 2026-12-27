# Cómo se construyó Musa, commit por commit

Este repositorio no es una copia del código final: es su **historia**. Cada rama `feature/NN-…` es un paso, cada commit
un cambio que compila, y cada merge a `develop` deja el proyecto funcionando. Leído en orden, cuenta cómo una idea
(«los objetos son células que se hablan con mensajes») se volvió una tienda online de arte que corre sobre memoria,
RabbitMQ, Azure Service Bus o Amazon SQS sin reescribirse.

```bash
git log --graph --oneline --first-parent develop   # los 56 pasos, uno por merge
git log --graph --oneline --all                     # con las ramas y las versiones
git log --reverse --format='%h %s' develop -- src/Musa.Demo/Dominio/Pedido.cs   # cómo mutó una célula
git checkout v0.2 && dotnet run --project src/Musa.Demo -- --todas             # el proyecto en cualquier punto
```

## Las dos fases (y por qué una es reconstrucción)

| Fase | Commits | De dónde sale |
|---|---|---|
| **A · Fundación** (`feature/00` a `feature/16`) | 30 commits atómicos, de lo abstracto a lo concreto | El primer commit real traía las escenas 1–11 de una sola vez (33 archivos). Aquí se **desarmó** en orden de dependencias: cada commit agrega una pieza, compila y arranca (`--escena 99` construye el contenedor de DI con `ValidateOnBuild`). El árbol final es **idéntico** al de aquel commit. |
| **B · Evolución** (`feature/17` a `feature/54`) | los 59 commits reales | La historia verdadera de las escenas 12–42: mismos árboles, mismos mensajes (`test:` antes de `feat:`), mismos autores y fechas. Solo se reescribió un mensaje que no decía nada (escena 12; el original queda citado). |

## Git flow

- **`main`** solo recibe versiones (merge desde `develop` con etiqueta): `v0.1` fundación, `v0.2` los 11 conceptos, `v0.3` de tienda a plataforma, `v0.4` mensajería confiable, `v0.5` distribuido sin caos, `v1.0` la versión que se muestra.
- **`develop`** recibe cada feature con `--no-ff`: su primer padre es el paso anterior, así `--first-parent` se lee como un índice.
- **`feature/NN-…`** sale de `develop` y vuelve a ella. Excepción real: **SQS** (`feature/51` a `53`) salió de la escena 39 **en paralelo** con Service Bus; al integrarse chocó con Service Bus y la observabilidad, y sus merges llevan la resolución verdadera (el mensaje lo cuenta).

## El mapa del código, de lo más abstracto a lo más concreto

```mermaid
mindmap
  root((Musa))
    v0.1 Fundación
      Cascarón · Ui · IEscena · raíz de composición
      Membrana · Resultado · 9 tablas · Pedido · reglas · cargos · Notificador
      Puertos y adaptadores · memoria · SQL Server
      Hormonas · bus · receptores
      Caso de uso · ServicioPedidos
    v0.2 Los 11 conceptos
      Escenas 1 a 11
    v0.3 De tienda a plataforma
      Variante · Dinero · Vendedor · Ejemplar · Creador
      Idempotencia · en línea · curación · negociación · liquidaciones
    v0.4 Mensajería confiable
      Sub-pedido · umbrales · bandeja de salida · muertos · acuerdo único · RabbitMQ · pieza única
    v0.5 Distribuido sin caos
      Proceso aparte · contrato · fallas permanentes · bandeja compartida · solo el contrato · fila por receptor · puertos · capacidades
    v1.0
      Service Bus · SQS · mapa mental · observabilidad · pendientes
```

### Fase A, paso a paso (cada línea es un commit)

| Rama | Qué nace | El concepto |
|---|---|---|
| `main` | `.gitignore` | El repositorio existe |
| `feature/00-cascaron` | solución y proyecto · `Ui` · `IEscena` · raíz de composición con DI y menú | Un único lugar conoce las clases concretas; `ValidateOnBuild` falla al arrancar si falta un registro |
| `feature/01-membrana-del-dominio` | `Resultado` · las 9 tablas como records · **`Pedido`** · reglas de descuento · cargos de envío · `Notificador` | La célula y su membrana (Alan Kay); polimorfismo; composición; Template Method |
| `feature/02-puertos-y-adaptadores` | `ILectorCatalogo` e `IRepositorioPedidos` · catálogo en memoria · pedidos en memoria · SQL Server con `MUSA_CONN` | Segregación de interfaces e inversión de dependencias |
| `feature/03-hormonas` | bus (`Channel`) · receptores Inventario, Notificaciones, Lealtad | Quien publica no sabe quién escucha |
| `feature/04-caso-de-uso` | `ServicioPedidos` | Orquestar sin calcular; solo abstracciones · **v0.1** |
| `feature/05` a `15` | una escena por rama (1 a 11) | Alan Kay, OOP, interfaz vs. abstracta, SOLID, DI, async, paralelo, eventos, Rx, acoplamiento, composición |
| `feature/16-readme` | README del demo | **v0.2** |

`Program.cs` y el `.csproj` crecen con el proyecto: cada versión registra solo lo que ya existe (el paquete de SQL Server
llega con su adaptador; Rx.NET, con la escena 9).

### Fase B: cómo mutaron las células

La célula **`Pedido`** cambió en 10 commits y nunca se reescribió: cada escena le agregó un mensaje o un campo opcional
al final, y lo de siempre siguió siendo su caso más simple.

| Escena | Qué aprendió `Pedido` |
|---|---|
| 1 | Su membrana: agregar líneas, descontar, enviar, completar, cancelar |
| 12 | La subdivisión de envío, como foto |
| 14 | A vender **variantes** (lo de siempre es la variante única) |
| 16 | Su **moneda**: no mezcla monedas sin tipo de cambio |
| 17 | Sus **sub-pedidos** por vendedor (Musa es el #1) |
| 18 | A vender un **ejemplar** concreto |
| 21 | A ser **en línea**: sucursal y empleado, los dos o ninguno |
| 23 | A aceptar un **precio acordado** |
| 25 | El **estado por sub-pedido**: cada vendedor despacha lo suyo |
| 31 | Un **ejemplar a precio acordado** |

`Program.cs` (la raíz de composición) cambió en 30 commits: es el termómetro de lo que llega. El bus pasó de
`Mensajeria/Bus.cs` a `Musa.Plataforma` (escena 36) y cambió 12 veces: bandeja de entrada (20), reintentos y muertos (28),
fallas permanentes (34), bandeja compartida (35), una fila por receptor (37) y trazas (42).

### El ritual que se repite

Desde la escena 14, casi cada rama trae **dos** commits:

1. `test:` fija lo que ya funciona (caracterización) — se escribe **antes** del cambio.
2. `feat:` o `refactor:` cambia el código, y esas pruebas siguen verdes sin tocarlas.

Compáralo tú: `git show feature/33-escena-25-sub-pedido~1` (la caracterización) y `git show feature/33-escena-25-sub-pedido` (el cambio).

## Para la entrevista: cómo contar el proyecto en 5 minutos

1. **La idea** (v0.1): células con membrana que se hablan por hormonas; un solo lugar conoce lo concreto.
2. **Los principios** (v0.2): cada uno de los 11 conceptos tiene una escena que lo muestra sobre las 9 tablas reales.
3. **Evolucionar sin reescribir** (v0.3): la variante, el dinero, el vendedor #1… siempre «lo de hoy es el caso más simple».
4. **Que nada se pierda** (v0.4): idempotencia, bandeja de salida, mensajes muertos, operaciones atómicas.
5. **Distribuir sin caos** (v0.5 y v1.0): contrato explícito, procesos aparte que solo comparten el contrato, tres brokers con
   las mismas pruebas, y una traza que sigue un pedido de punta a punta.

Lo que falta está en [`pendientes.md`](pendientes.md); el mapa de los 42 conceptos, en [`mapa-mental.md`](mapa-mental.md).
