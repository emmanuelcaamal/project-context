# ProjectContext

Herramienta personal para gestionar contexto de proyectos y consultar con Claude API u Ollama.

## Requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- (Opcional) [Ollama](https://ollama.com) con un modelo descargado

## Levantar el proyecto

```bash
cd ProjectContext
dotnet run
```

Abre en el navegador: http://localhost:5080

## Configuración

### Opción A — .env (recomendado para desarrollo)

Crea un archivo `.env` en la raíz del proyecto:

```bash
Claude__ApiKey="sk-ant-..."
Claude__Model="claude-haiku-4-5-20251001"
Ollama__Url="http://localhost:11434"
Ollama__Model="llama3"
```

La app carga automáticamente `.env` al iniciar.

### Opción B — appsettings.json

Edita `appsettings.json` antes de correr:

```json
{
  "Claude": {
    "ApiKey": "sk-ant-...",
    "Model": "claude-haiku-4-5-20251001"
  },
  "Ollama": {
    "Url": "http://localhost:11434",
    "Model": "llama3"
  }
}
```

### Opción C — Variables de entorno (estilo AWS double-underscore)

```bash
export Claude__ApiKey="sk-ant-..."
export Claude__Model="claude-sonnet-4-6"
export Ollama__Model="llama3.2"
dotnet run
```

### Opción D — Desde la UI

En la app, ícono de configuración (⚙) → ingresa API Key y URL de Ollama.
Los valores se aplican en runtime pero no persisten al reiniciar.

## Modelos disponibles (Claude)

| Modelo     | ID                          | Costo           |
| ---------- | --------------------------- | --------------- |
| Haiku 4.5  | `claude-haiku-4-5-20251001` | $1/$5 por MTok  |
| Sonnet 4.6 | `claude-sonnet-4-6`         | $3/$15 por MTok |
| Opus 4.6   | `claude-opus-4-6`           | $5/$25 por MTok |

## Uso con Ollama

```bash
# Instalar modelo
ollama pull llama3

# Ollama corre automáticamente en http://localhost:11434
```

## Estructura de datos

Los proyectos se guardan como JSON en `Data/projects/`:

```
Data/
  projects/
    abc12345.json   ← Proyecto Bonnus OpenAPI
    def67890.json   ← Proyecto Cablered
```

## Modo de enrutamiento automático

El modo **Auto** detecta la complejidad de la consulta:

- Palabras clave técnicas (arquitectura, refactor, diseña...) → **Claude API**
- Consultas simples → **Ollama local**

Puedes forzar un backend haciendo clic en el badge del modelo.
