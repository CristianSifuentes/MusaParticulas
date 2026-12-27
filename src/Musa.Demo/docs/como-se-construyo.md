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
