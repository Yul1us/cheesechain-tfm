# Checkpoint 001 — Sesión 2026-05-18

## Estado al cerrar la sesión

### ✅ Completado hoy
- Smart contract `CheeseChain.sol` compilado (via_ir + optimizer)
- 17/17 tests Foundry pasando (`forge test -vv`)
- Contrato desplegado en Anvil: `0x5FbDB2315678afecb367f032d93F642f64180aa3`
- ABI generado en `src/CheeseChain.Client/wwwroot/abi/CheeseChain.json`
- PostgreSQL 16 corriendo en Docker (`docker compose up -d`)
- 5 tablas creadas automáticamente: actores, lotes, checkpoints, transferencias, pagos_stripe
- pgAdmin accesible en http://localhost:5050
- Scripts SQL: PostgreSQL + SQLite + SQL Server (referencia)
- Carpeta renombrada Migrations/ → Scripts/
- Documentación MFM actualizada con PostgreSQL + Docker
- CLAUDE.md creado para continuidad de sesiones
- docker-compose.yml con PostgreSQL + pgAdmin

### ⏭️ Próximo paso al retomar
1. Verificar que Docker Desktop está corriendo (`docker ps`)
2. Verificar que Anvil está corriendo en puerto 8545
3. Crear solución .NET:
```powershell
dotnet --version
cd C:\Users\JULIO\Documents\ProyectosBlockchain\CheeseChain\src
dotnet new sln -n CheeseChain
```

## Entorno de Desarrollo
| Herramienta | Versión | Estado |
|-------------|---------|--------|
| Docker Desktop | 29.4.3 | ✅ |
| Foundry (forge/anvil) | 1.5.1-stable | ✅ |
| forge-std | v1.16.1 | ✅ |
| PostgreSQL | 16-alpine (Docker) | ✅ |
| pgAdmin | latest (Docker) | ✅ |
| .NET SDK | pendiente verificar | ⏳ |

## Comandos para retomar
```powershell
# 1. Levantar base de datos
cd C:\Users\JULIO\Documents\ProyectosBlockchain\CheeseChain
docker compose up -d

# 2. Levantar Anvil (terminal separada)
anvil

# 3. Redesplegar contrato si Anvil fue reiniciado
cd sc
forge script script/Deploy.s.sol --rpc-url http://localhost:8545 --private-key 0xac0974bec39a17e36ba4a6b4d238ff944bacb478cbed5efcae784d7bf4f2ff80 --broadcast

# 4. Verificar tests
forge test -vv
```
