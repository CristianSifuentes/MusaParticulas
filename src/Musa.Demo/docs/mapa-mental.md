# Mapa mental: de lo más abstracto a lo más concreto

Una sola pregunta atraviesa las 41 escenas del demo: **¿puede este código crecer sin reescribirse y sin desatar el caos?**

> Las escenas 40 (Azure Service Bus) y 41 (Amazon SQS) son caminos independientes desde la escena 39, en ramas separadas: el mapa las muestra juntas porque responden la misma pregunta con dos nubes distintas.
El mapa la baja en seis niveles. Cada nivel se apoya en el anterior: primero una forma de pensar, después los principios,
después el ritual para cambiar, y recién entonces los cambios concretos de negocio, de comunicación y de código.

Para aprender rápido sin perder contexto, léelo de arriba hacia abajo. Para preparar una entrevista, al revés: toma una escena
y súbela hasta su idea (la columna «Idea» de cada tabla es la respuesta corta).

```mermaid
mindmap
  root((Código que crece sin caos))
    N1 Forma de pensar
      Células y membranas
      Hormonas entre células
      El caso más simple
      La foto del momento
      Lo único lo decide la base
      Nada se pierde en silencio
      Se comparte el contrato
    N2 Principios
      OOP y SOLID
      Interfaz o abstracta
      Inyección de dependencias
      Asíncrono y paralelo
      Eventos y Rx
      Acoplamiento y cohesión
      Composición
      Resultado o excepción
    N3 Ritual para cambiar
      Caracterizar antes
      Expandir y contraer
      Opcional y al final
      Lector tolerante
      Funciones de aptitud
      Decisiones y riesgos escritos
    N4 El negocio evoluciona
      Catálogo
        Variante
        Ejemplar
        Creador
        Capacidades
      Dinero
        Moneda
        Umbrales
      Plataforma
        Vendedor uno
        Pedido en línea
        Sub-pedido
        Liquidaciones
      Comercial
        Negociación
        Acuerdo único
        Pieza única
      Curación
      Organización
        Subdivisión
        Organigrama
    N5 La comunicación se distribuye
      Entes externos
      Idempotencia
      Bandeja de salida
      Mensajes muertos
      Fallas permanentes
      Fila por receptor
      Contrato explícito
      Broker RabbitMQ
      Proceso aparte
      Bandeja compartida
      Solo el contrato
      Puertos
      Broker gestionado
        Azure Service Bus
        Amazon SQS
    N6 Lo concreto
      Proyectos
      Las 9 tablas
      Pruebas
      Comandos
```
