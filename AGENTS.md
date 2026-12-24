# Alcalasoft Construcciones — Instrucciones para asistentes de IA

## Propósito

Alcalasoft Construcciones es una aplicación de gestión empresarial para constructoras,
autónomos de construcción y empresas de reforma, rehabilitación, vivienda y obra civil
de pequeña y mediana escala en España.

## Arquitectura y tecnologías

- C# y .NET 10.
- WPF con MVVM.
- Capas: `Domain`, `Application`, `Infrastructure` y `Wpf`.
- Firebird como base de datos cliente/servidor.
- Migraciones propias mediante scripts SQL embebidos.
- Concurrencia optimista.
- Configuración, logging y backup/restore existentes en la plantilla.
- Domain no depende de otras capas.
- Application puede depender de Domain.
- Infrastructure puede depender de Application y Domain.
- WPF puede depender de Application e Infrastructure.

Domain contiene entidades y reglas; Application contiene casos de uso, DTOs y contratos;
Infrastructure implementa persistencia Firebird; WPF contiene Views, ViewModels y
composición de la interfaz.

## Idioma y nomenclatura

- Código, clases, métodos, propiedades, DTOs, Value Objects, repositorios, tablas,
  migraciones y ViewModels: inglés.
- Todos los identificadores técnicos siguen PascalCase/camelCase según la convención C#.
- Interfaz visible: español de España.
- Usar terminología habitual en España: NIF/CIF, razón social, nombre comercial,
  dirección fiscal, código postal, provincia, obra, presupuesto, proveedor, albarán,
  factura, certificación, pedido de compra y coste de obra.

## Interfaz e identidad visual

La interfaz debe ser moderna, profesional, elegante, diferenciadora y productiva.
Evitar estética ERP clásico o WinForms antiguo. Inspiración: Microsoft 365, Power BI
y SaaS modernos. Prioridad: productividad, claridad y consistencia.

- Principal: naranja construcción/maquinaria.
- Secundario: gris antracita.
- Estados: azul para información/acciones, verde correcto, amarillo advertencia,
  rojo error.
- Son aceptables navegación lateral, paneles, tarjetas e iconografía consistente.
- Todo texto visible debe estar en español de España.

## Reglas de desarrollo

- Mantener la separación de capas y las referencias aprobadas.
- No introducir service locator ni estado global mutable.
- Views y ViewModels no acceden directamente a Firebird ni Infrastructure.
- La capa WPF puede referenciar Infrastructure exclusivamente desde el Composition Root para configurar las dependencias.
- Las consultas y filtros se ejecutan en servidor; no cargar tablas completas para
  filtrar en WPF.
- View code-behind mínimo y limitado a comportamiento de la vista.
- Usar nullable reference types, async/await y `CancellationToken` cuando proceda.
- No usar `async void` salvo manejadores de eventos necesarios.
- No ocultar errores ni devolver éxito ante fallos.
- Favorecer soluciones simples; evitar abstracciones y dependencias innecesarias.
- No incluir secretos ni credenciales.
- No añadir paquetes NuGet sin explicar necesidad/alternativa y obtener aprobación.
- No modificar migraciones ya aplicadas.
- Mantener el Customer legacy mientras dure la transición; Customers V1 coexiste
  temporalmente.
- No implementar funcionalidades, refactorizaciones ni cambios arquitectónicos sin
  autorización expresa.

## Diseño funcional

Cada diseño nuevo debe incluir:

1. Entidades y Value Objects.
2. Casos de uso.
3. Esquema Firebird.
4. Migraciones.
5. ViewModels.
6. Pantallas.
7. Estrategia de pruebas.
8. Sección `Código ↔ Interfaz`.

Los diseños deben considerar la evolución futura: BC3/FIE-BDC, presupuestos, obras,
compras, ventas, certificaciones, costes, facturación y gestión documental.

## Metodología por fases

Flujo obligatorio: `Diseño → Revisión → Implementación → Tests → UI`.

No implementar una funcionalidad compleja sin diseño previo y aprobación. Limitar los
cambios al alcance autorizado.

## Política de pruebas

- Añadir Domain Tests para reglas e invariantes.
- Añadir Application Tests para casos de uso, resultados y concurrencia.
- Añadir Integration Tests para Firebird, SQL, migraciones y transacciones.
- Añadir ViewModel Tests para comandos, estados, errores y navegación.
- Tras cambios de implementación ejecutar, cuando corresponda, `dotnet restore`,
  `dotnet build` y `dotnet test`.
- No considerar una fase completa si falla la compilación o sus pruebas.
- Comunicar errores y warnings introducidos.

## Inicio de sesión para asistentes de IA

Todo asistente nuevo debe:

1. Leer este `AGENTS.md`.
2. Leer `docs/AI/CURRENT_STATUS.md`.
3. Leer `docs/AI/NEXT_STEPS.md`.
4. Revisar la documentación existente relevante.
5. Inspeccionar el código antes de modificarlo.
6. Respetar las decisiones arquitectónicas y el alcance aprobado.
7. No repetir ni rehacer trabajo ya aprobado.
8. Actualizar `CURRENT_STATUS.md` y `NEXT_STEPS.md` al finalizar cada fase aprobada.

