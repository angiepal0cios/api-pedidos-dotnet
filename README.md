# API de pedidos sin duplicados

[![CI](https://github.com/angiepal0cios/api-pedidos-dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/angiepal0cios/api-pedidos-dotnet/actions/workflows/ci.yml)

API REST en **.NET 10** que garantiza que un pedido se registre **una sola vez**, aunque el usuario haga doble clic, se corte la conexión o dos peticiones lleguen a la vez.

**Stack:** C# · ASP.NET Core (Minimal APIs) · Entity Framework Core · SQL Server · Docker · xUnit · GitHub Actions

## El problema

Un pedido que se registra dos veces no es solo un dato repetido: cuenta como doble venta, infla comisiones y traba a las áreas que siguen. Bloquear el botón en el frontend ayuda, pero no cubre los reintentos por red, dos pestañas abiertas ni las llamadas directas a la API.

## La solución

El cliente manda una cabecera `Idempotency-Key` con un identificador único **por intento de compra**.

| Caso | Respuesta |
|---|---|
| Clave nueva | `201`: crea el pedido |
| Misma clave y mismo pedido | `200`: devuelve el pedido que ya existe |
| Misma clave y otro pedido | `422`: la clave ya se usó |
| Sin clave | `400` |

```
Petición → límite de peticiones → X-Api-Key → validación → ¿existe la clave? → INSERT → índice único
                                                                  │                          │
                                                                  └── devuelve el existente ◄┘
```

## Decisiones técnicas

- **La garantía está en la base de datos.** Consultar antes de guardar no basta: dos peticiones simultáneas pueden no encontrar nada y guardar las dos. El índice único sobre la clave rechaza a la segunda, incluso con varias copias de la API corriendo.
- **El rechazo no es un error para el usuario.** Si el índice rechaza un pedido, la API busca el que sí entró y lo devuelve.
- **Huella del contenido (SHA-256).** Detecta si alguien reutiliza la clave con un pedido distinto.
- **El total lo calcula el servidor.** Lo que mande el cliente se ignora.
- **Seguridad:** clave de acceso comparada en tiempo constante, límite de peticiones por IP, tamaño máximo del cuerpo, contenedor sin privilegios y ningún secreto en el código.

## Cómo ejecutarlo

**Con Docker y SQL Server**

```bash
cp .env.example .env     # en PowerShell: Copy-Item .env.example .env
docker compose up --build
```

La API queda en `http://localhost:8080`.

**Sin Docker, con SQLite** (requiere el SDK de .NET 10)

```powershell
$env:ApiKey = "mi-clave-local"
dotnet run --project src/Pedidos.Api --urls http://localhost:8080
```

**Para probarla**, envía dos veces lo mismo y revisa que el `id` no cambie:

```bash
curl -i http://localhost:8080/api/pedidos \
  -H "X-Api-Key: mi-clave-local" -H "Idempotency-Key: compra-001" -H "Content-Type: application/json" \
  -d '{"cliente":"Ana Torres","producto":"Internet 200 Mbps","cantidad":1,"precioUnitario":89.90}'
```

## Pruebas

```bash
dotnet test --solution Pedidos.slnx
```

La más importante manda **20 peticiones a la vez con la misma clave**: se crea un solo pedido y las 20 reciben el mismo `id`. En GitHub Actions, las mismas pruebas corren con SQLite y contra un SQL Server real.

## Límites conocidos

- La base se crea con `EnsureCreated`. Para evolucionar el esquema en producción usaría migraciones de EF Core.
- Las claves no vencen. En producción las limpiaría después de un plazo, por ejemplo 24 horas.
- Una sola `X-Api-Key` sirve para una demo. Con varios clientes usaría OAuth 2.0 y separaría las claves de idempotencia por cliente.

---

Proyecto personal, desarrollado con apoyo de IA (Claude).
