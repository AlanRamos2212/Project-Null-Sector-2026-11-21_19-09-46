# Reporte de pruebas — Project Null Sector

## 1. Resumen

| Campo | Resultado |
|---|---|
| Alcance | Revisión estática de scripts de salud, jugador, enemigos, pickups, oleadas, meta y GameManager. |
| Pruebas Play Mode / Build | No ejecutadas en esta revisión; requieren abrir el proyecto en Unity y jugar las escenas. |
| Resultado | Se registran 20 hallazgos por severidad (5 por nivel) derivados de rutas y configuraciones visibles en el código. Deben reproducirse en Unity antes de considerarse defectos confirmados en ejecución. |
| Referencias principales | `Assets/Scripts/Core/HealthSystem.cs`, `GameManager.cs`, `Hazard.cs`, `Pickup.cs`, `GoalZone.cs`, `WaveManager.cs`; `Assets/Scripts/Player/PlayerController.cs` y `Bullet.cs`. |

Este documento no presenta una ejecución de pruebas como si hubiera ocurrido. Los resultados etiquetados como **fallo estático** describen lo que se desprende de la implementación inspeccionada y proponen una reproducción verificable.

## 2. Criterios de severidad

- **Crítica (S1):** puede bloquear una partida o dejar sin una función esencial bajo una configuración o ruta válida.
- **Alta (S2):** rompe una mecánica central o el flujo de juego de forma importante.
- **Media (S3):** causa fallos funcionales en configuraciones habituales o en casos límite reproducibles.
- **Baja (S4):** inconsistencia, problema de persistencia o de interfaz con impacto limitado.

## 3. Matriz de cobertura estática

| Área | Comprobación | Resultado |
|---|---|---|
| Eventos | `HealthSystem` y `GameManager` publican cambios de salud, puntaje, intentos, muerte y fin de partida. | Evidencia encontrada; suscripciones necesitan prueba en Play Mode. |
| Comportamientos | `EnemyAI` patrulla, persigue y puede atacar a distancia; `WaveManager` coordina oleadas. | Evidencia encontrada; validar escenas y referencias serializadas. |
| Acciones | Movimiento, salto, ataque cercano y disparo están implementados en `PlayerController`. | Evidencia encontrada; requiere Input Actions asignado para jugar. |
| Colisiones | Triggers detectan peligros, pickups, proyectiles, caída y meta. | Evidencia encontrada; validar tags, colliders y capas en cada escena. |
| Puntaje | `Pickup` suma puntos a través de `GameManager.AddScore`. | Evidencia encontrada; no hay pruebas automatizadas observadas en este alcance. |
| Vidas / intentos | `HandlePlayerDeath` consume reinicios, reaparece o activa `GameOver`. | Evidencia encontrada; validar muerte, caída y persistencia de checkpoints. |

## 4. Incidencias por severidad

### 4.1 Crítica (S1) — 5 hallazgos estáticos

**S1-01 — Salud máxima cero puede invalidar el cálculo de salud.**<br>
**Reproducción:** configurar `maxHealth` en `0` y recibir daño o consultar el porcentaje.<br>
**Resultado esperado:** impedir el valor inválido o informar claramente el error.<br>
**Resultado estático:** el porcentaje se calcula dividiendo por `maxHealth`; no se observa validación del mínimo en `Awake` ni en el setter.

**S1-02 — Establecer salud en cero no emite el evento de muerte.**<br>
**Reproducción:** llamar `HealthSystem.SetHealth(0f)` mientras el GameManager está suscrito a `OnDeath`.<br>
**Resultado esperado:** ejecutar la misma ruta de muerte que `TakeDamage` y actualizar intentos/GameOver.<br>
**Resultado estático:** `SetHealth` marca `IsDead` y publica `OnHealthChanged`, pero no llama a `Die()` ni a `OnDeath`.

**S1-03 — Sin `GameManager`, caer no permite reaparición.**<br>
**Reproducción:** entrar en `FallDeathZone` sin instancia de `GameManager`.<br>
**Resultado esperado:** recuperar al jugador o bloquear la configuración de la escena con un diagnóstico.<br>
**Resultado estático:** `FallDeathZone` registra un error y retorna; no ejecuta reinicio alternativo.

**S1-04 — La meta puede quedar bloqueada si falta el GameManager.**<br>
**Reproducción:** entrar en una `GoalZone` con `triggerVictory = true` y sin `GameManager`.<br>
**Resultado esperado:** permitir reintentar o mostrar un estado recuperable tras el error.<br>
**Resultado estático:** `triggered` se establece antes de comprobar el GameManager; ante la ausencia, se registra el error y la zona ya no vuelve a procesar al jugador.

**S1-05 — Sin asignar Input Actions, el jugador pierde todas las entradas configuradas.**<br>
**Reproducción:** dejar vacío `PlayerController.inputActions` e iniciar una escena de juego.<br>
**Resultado esperado:** ejecutar movimiento, salto y ataque o mostrar un error bloqueante de configuración.<br>
**Resultado estático:** el código avisa que el asset falta y solo registra acciones cuando la referencia no es nula; no hay un fallback de entrada.

### 4.2 Alta (S2) — 5 hallazgos estáticos

**S2-01 — Daño negativo puede aumentar la salud por encima del máximo.**<br>
**Reproducción:** llamar `TakeDamage(-10f)` a una entidad con salud completa.<br>
**Resultado esperado:** rechazar el daño negativo o tratarlo como curación limitada.<br>
**Resultado estático:** se resta el valor sin validar que sea positivo; `currentHealth` puede superar `maxHealth`.

**S2-02 — Puntaje negativo puede producir un total negativo.**<br>
**Reproducción:** llamar `GameManager.AddScore(-1)`.<br>
**Resultado esperado:** ignorar/rechazar valores negativos o aplicar una regla de penalización explícita.<br>
**Resultado estático:** `AddScore` suma directamente `amount` y notifica el total sin limitarlo.

**S2-03 — Un Hazard no encuentra la salud si está en otro nivel de la jerarquía.**<br>
**Reproducción:** ubicar `HealthSystem` en un padre del objeto etiquetado como jugador y dejar el collider en un hijo.<br>
**Resultado esperado:** aplicar el daño al sistema de salud del jugador.<br>
**Resultado estático:** `Hazard` solo busca `other.GetComponent<HealthSystem>()`; si no lo encuentra, sale sin daño.

**S2-04 — Un botiquín puede consumirse sin curar en configuración con collider hijo.**<br>
**Reproducción:** recoger un `Pickup` de curación con `HealthSystem` en un padre y el collider en un hijo etiquetado `Player`.<br>
**Resultado esperado:** encontrar la salud del jugador, curar y consumir el objeto.<br>
**Resultado estático:** el objeto suma puntos y se marca recogido, pero `health` puede ser nulo porque solo se busca en el collider recibido.

**S2-05 — El ataque cuerpo a cuerpo no detecta salud colocada en el padre del collider enemigo.**<br>
**Reproducción:** colocar el collider del enemigo en un hijo y `HealthSystem` en el padre.<br>
**Resultado esperado:** aplicar daño a la entidad enemiga.<br>
**Resultado estático:** `PerformMeleeAttack` consulta `hit.GetComponent<HealthSystem>()` sin buscar en padre o hijos.

### 4.3 Media (S3) — 5 hallazgos estáticos

**S3-01 — El proyectil del jugador puede atravesar un collider hijo de un enemigo.**<br>
**Reproducción:** colisionar con un trigger hijo cuyo padre contiene `HealthSystem`.<br>
**Resultado esperado:** aplicar daño y destruir el proyectil.<br>
**Resultado estático:** `Bullet` solo consulta `HealthSystem` en `other`; si no lo encuentra y el collider es trigger, no destruye el proyectil.

**S3-02 — Salir con un collider puede cancelar el daño de contacto aunque otro siga dentro.**<br>
**Reproducción:** configurar varios colliders del jugador; mantener uno solapado con el enemigo y retirar el otro.<br>
**Resultado esperado:** mantener el estado de contacto mientras quede un collider solapado.<br>
**Resultado estático:** cualquier `OnTriggerExit2D` del jugador pone `isPlayerInContact = false` sin contar los colliders restantes.

**S3-03 — Reactivar un WaveManager deshabilitado puede dejar la oleada sin eventos de muerte.**<br>
**Reproducción:** deshabilitar el objeto durante una oleada y volverlo a habilitar.<br>
**Resultado esperado:** restablecer las suscripciones o reiniciar la secuencia de manera consistente.<br>
**Resultado estático:** `OnDisable` elimina suscripciones; `started` permanece activo y `Begin()` no vuelve a iniciar la oleada.

**S3-04 — IDs predeterminados de pickups pueden colisionar entre objetos con el mismo nombre.**<br>
**Reproducción:** colocar dos pickups con el mismo nombre en una escena y recoger uno; volver a cargar la escena.<br>
**Resultado esperado:** restaurar solo el objeto recogido.<br>
**Resultado estático:** el ID de respaldo se forma con nombre de escena y nombre de objeto; dos objetos homónimos comparten ID.

**S3-05 — Un daño `NaN` puede contaminar el estado de salud.**<br>
**Reproducción:** llamar `TakeDamage(float.NaN)` mediante una llamada de prueba.<br>
**Resultado esperado:** rechazar entradas no finitas sin alterar la salud.<br>
**Resultado estático:** no se valida la finitud del valor antes de actualizar la salud; el resultado puede ser un porcentaje no numérico y no activar la condición de muerte.

### 4.4 Baja (S4) — 5 hallazgos estáticos

**S4-01 — El evento de oleada entrega índice desde cero, mientras el mensaje al jugador cuenta desde uno.**<br>
**Reproducción:** suscribirse a `WaveManager.OnWaveStarted` y observar la primera oleada.<br>
**Resultado esperado:** índice documentado o consistente con el número mostrado.<br>
**Resultado estático:** la primera notificación entrega `currentWaveIndex` (0), mientras el mensaje de interfaz usa `currentWaveIndex + 1`.

**S4-02 — Cambiar el nombre o la jerarquía de un pickup puede invalidar su ID de respaldo persistente.**<br>
**Reproducción:** recoger un objeto sin `pickupId` y luego renombrarlo o moverlo bajo otro padre.<br>
**Resultado esperado:** conservar la identidad persistente del pickup.<br>
**Resultado estático:** el identificador de respaldo deriva de escena y nombre; la ruta cambia al renombrar o reubicar el objeto.

**S4-03 — La UI inicializa la barra de salud al 100 % sin leer el valor real del HealthSystem.**<br>
**Reproducción:** crear la UI mientras el jugador tiene menos del máximo de salud y observar el primer frame antes de un nuevo evento.<br>
**Resultado esperado:** mostrar inmediatamente la salud real.<br>
**Resultado estático:** `UIManager.Awake` llama `UpdateHealthUI(1f)` de forma fija.

**S4-04 — El mensaje de zona completada puede quedar visible indefinidamente.**<br>
**Reproducción:** configurar `GoalZone.delay` a cero y entrar en la zona.<br>
**Resultado esperado:** ocultar el mensaje tras un tiempo finito, independiente del tiempo de transición.<br>
**Resultado estático:** `GoalZone` pasa `delay` como duración del mensaje; `UIManager.ShowTutorialMessage` solo programa su ocultación cuando `duration > 0`.

**S4-05 — El umbral crítico excluye exactamente el 30 %.**<br>
**Reproducción:** fijar la salud exactamente en 30 % y observar el estado.<br>
**Resultado esperado:** confirmar el límite documentado para el jugador.<br>
**Resultado estático:** la entrada crítica usa comparación estricta `< criticalThreshold`; exactamente 30 % no activa el estado. La salida crítica usa `>=`.

## 5. Próximas pruebas manuales en Unity

1. Ejecutar una partida completa durante al menos cinco minutos sin reiniciar la escena; registrar menú, carga, recorrido, oleadas, meta y cualquier bucle involuntario.
2. Verificar controles con teclado y mouse, con y sin arma, y comprobar el disparo hacia arriba.
3. Confirmar daño de enemigos, proyectiles y peligros; medir el enfriamiento del daño de contacto.
4. Comprobar la secuencia de salud: máximo, umbral crítico, recuperación, muerte y actualización del HUD.
5. Recoger varios tipos de pickup, guardar/cargar y confirmar persistencia e incremento del puntaje.
6. Probar muerte con intentos disponibles y con cero intentos; verificar posición de reaparición en inicio y checkpoint.
7. Completar oleadas y jefe; comprobar eventos, mensajes, barras y acceso a la zona de meta.
8. Repetir las rutas S1–S4 variando jerarquía de colliders, referencias del Inspector, valores extremos y activación/desactivación de objetos.

## 6. Conclusión

La inspección confirma que el código contiene implementaciones para eventos, comportamientos, acciones, colisiones, puntaje y reinicios. No confirma todavía que todas las escenas estén configuradas correctamente ni que el juego supere una sesión real de cinco minutos. Las 20 incidencias son hallazgos estáticos propuestos para reproducir y validar antes de asignarles estado definitivo.
