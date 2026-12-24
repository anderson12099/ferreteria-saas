# Convenciones de documentación

## Códigos
- **RF-<MÓD>-nnn** requerimiento funcional · **RN-<MÓD>-nnn** regla de negocio · **RNF-nnn** no funcional · **HU-<MÓD>-nnn** historia de usuario · **ADR-nnn** decisión arquitectónica.
- `<MÓD>` = INV, IMP, POS, CLI, PRV, COT, FAC, PRD, CCS, REP, EXT, ECO, CFG (configuración visual por empresa), TEN (multi-tenant), SEG.

## Plantilla de ADR
```
### ADR-nnn — Título
- Estado: Propuesta | Aprobada | Reemplazada por ADR-xxx
- Contexto:
- Alternativas evaluadas:
- Decisión:
- Consecuencias (positivas / negativas):
- Riesgos y mitigación:
- Fecha de aprobación:
```

## Plantilla de módulo
Objetivo · Alcance (dentro/fuera) · Actores · Funcionalidades · Historias de usuario · Reglas de negocio · Campos y validaciones · Estados y transiciones · Dependencias · Criterios de aceptación · Entidades relacionadas.

## Formato de cierre de cada paso
Al terminar un paso, entrega:
1. **Resumen** (máx. 10 líneas).
2. **ADRs propuestos** en la plantilla anterior.
3. **Supuestos nuevos** y **decisiones pendientes**.
4. **Qué debo aprobar** para pasar al siguiente paso.
