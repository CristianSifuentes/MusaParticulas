# MusaParticulas

El cascarón de **Musa** (la rama `feature/00-cascaron` de [MusaEvolutivo](https://github.com/CristianSifuentes/MusaEvolutivo)), reconstruido en **20 commits pensados para teclearse a mano**, de lo más pequeño a lo completo: del vacío a un átomo.

📄 **La guía:** [`docs/paso-a-paso.pdf`](docs/paso-a-paso.pdf). Para cada paso trae qué teclear en la terminal, el diff exacto, la salida real de compilar y correr, y el porqué de cada decisión. Al final hay 5 experimentos para romperlo a propósito.

## De la partícula al átomo

| Paso | Nivel físico | En el código |
|---|---|---|
| 0 | El vacío | `.gitignore` (en `main`) |
| 1 | El espacio-tiempo | `dotnet new sln` |
| 2 | El Big Bang | `dotnet new console` |
| 3 | La gravedad | `dotnet sln add` |
| 4 | Las constantes | las propiedades del `.csproj`, comentadas |
| 5–6 | La primera luz | Musa dice su nombre (y en UTF-8: un `fix`) |
| 7–9 | El fotón y su espectro | `Ui`, la única voz de la consola |
| 10 | El neutrón estable | el candado de `Ui` (otro `fix`) |
| 11–14 | Los 6 quarks → el protón | los 6 miembros de `IEscena` |
| 15 | El gluón | `dotnet add package` + registro por reflexión |
| 16 | El bosón de Higgs | `ValidateOnBuild`: existe solo lo que se puede construir |
| 17–19 | Electrón, muón y tau | `--escena n`, `--todas`, el menú |
| 20 | Bosones W y Z | Ctrl+C cancela en orden |

## Ramas

- `main`: el paso 0.
- `feature/00-particulas`: los 20 pasos, uno por commit; cada uno compila y corre.
- `feature/01-guia`: esta guía.
- `develop`: las dos integradas.

```bash
git log --reverse --oneline feature/00-particulas      # los 20 pasos
git show <hash>                                         # el diff exacto de un paso
dotnet run --project src/Musa.Demo                      # el menú (vacío: aún no hay escenas)
dotnet run --project src/Musa.Demo -- --escena 1        # «No existe la escena 1»
```

Quitando los comentarios, el código final es idéntico al de `feature/00-cascaron`, y la salida es la misma byte por byte.
