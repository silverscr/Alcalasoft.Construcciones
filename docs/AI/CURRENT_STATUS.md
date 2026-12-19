# Estado actual

## Estado de fases

- **FASE 1A.1 — DOMAIN: completada.**
- **FASE 1A.2 — APPLICATION: completada.**
- **FASE 1A.3 — INFRASTRUCTURE: completada.**

Último resultado comunicado tras validar la Fase 1A.3: **202 tests correctos, 0 warnings
y 0 errores**. En esta fase documental no se han ejecutado de nuevo `restore`, `build`
ni `test`, conforme a las instrucciones vigentes.

## Implementación existente

### Domain

En `Customers/V1` están presentes:

- `Customer`
- `CustomerContact`
- `CustomerType`
- `CustomerCode`
- `TaxId`
- `EmailAddress`
- `PhoneNumber`
- `PostalAddress`

Existen reglas de validación y de contacto principal, junto con Domain Tests V1.

### Application

En `Customers/V1` están disponibles:

- DTOs de entrada, listado, detalle, búsqueda y paginación.
- `CustomerOperationResult`.
- `ICustomerRepository`.
- `CreateCustomer`
- `UpdateCustomer`
- `GetCustomerById`
- `SearchCustomers`
- `DeactivateCustomer`
- `ReactivateCustomer`
- `AddCustomerContact`
- `UpdateCustomerContact`
- `DeactivateCustomerContact`
- `SetPrimaryCustomerContact`

Existen Application Tests V1 con repositorio fake.

### Infrastructure

Existe `FirebirdCustomerRepository` V1 con:

- Persistencia de clientes y contactos.
- Búsqueda server-side.
- Paginación.
- Baja lógica y reactivación.
- Concurrencia optimista por versión.
- Gestión del contacto principal.

La migración `0002__create_customer_v1.sql` define las tablas V1, índices y generación
de `CustomerCode` mediante secuencia Firebird.

Existen Integration Tests Firebird V1 y pruebas del proveedor/runner de migraciones.

## Transición

El módulo `Customer` legacy de la plantilla permanece. `Customer V1` coexiste
temporalmente en paralelo para permitir la transición sin eliminar el ejemplo original.

## Alcance de cambios pendientes

No existe todavía una implementación WPF/UX de Customers V1. La siguiente fase es
exclusivamente de diseño y requiere aprobación antes de implementar.

