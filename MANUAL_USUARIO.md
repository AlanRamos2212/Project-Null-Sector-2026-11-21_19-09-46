# Manual de usuario — Project Null Sector

## 1. Acerca del juego

Controlas al androide NULL-13 en una aventura de acción y plataformas 2D. Explora las salas, supera peligros y oleadas de enemigos, reúne fragmentos de acceso, consigue equipo y llega a la zona de salida. La salud, el puntaje y los reinicios disponibles se muestran en el HUD.

El proyecto contiene varias escenas y rutas. La ruta activa depende de la escena desde la que se inicie el juego; la condición de victoria se configura en cada zona de meta.

## 2. Controles

Los controles corresponden al mapa `Player` de `Assets/Settings/InputSystem_Actions.inputactions` y al manejo de entrada de `Assets/Scripts/Player/PlayerController.cs`.

| Acción | Teclado / mouse | Comportamiento |
|---|---|---|
| Moverse | `A` / `D` o flechas izquierda / derecha | Caminar horizontalmente. |
| Saltar | `Espacio` | Saltar desde el suelo; el controlador admite hasta dos saltos consecutivos si `maxJumps` conserva su valor predeterminado. |
| Atacar | Clic izquierdo o `Enter` | Sin arma, ejecuta el ataque cercano. Con arma, dispara. |
| Apuntar hacia arriba | Mantener `W` o flecha arriba y atacar | Con arma equipada, orienta el disparo hacia arriba. |

El movimiento y el salto se procesan en el controlador del jugador. La acción de ataque decide entre ataque cercano y disparo según el equipo actual:

```csharp
if (hasWeapon)
{
    // Disparo; si se mantiene arriba, el tiro va hacia arriba.
    PerformShoot(shotDirection);
    return;
}

if (Time.time >= lastMeleeTime + meleeCooldown)
{
    PerformMeleeAttack();
    lastMeleeTime = Time.time;
}
```

Fragmento de `Assets/Scripts/Player/PlayerController.cs`.

> Si las entradas no responden, el proyecto requiere que el campo `Input Actions` del jugador tenga asignado `InputSystem_Actions.inputactions`.

## 3. Flujo básico de una partida

1. Inicia el juego desde el menú o desde la escena de juego que el proyecto tenga configurada.
2. Usa el HUD y las indicaciones en pantalla para orientarte.
3. Explora las salas, combate a los enemigos y recoge objetos útiles.
4. Activa los puntos de control al atravesarlos; estos registran la posición y guardan el progreso.
5. Si una puerta o salida está bloqueada, lee el mensaje mostrado y busca la llave correspondiente.
6. Completa las oleadas y derrota al jefe cuando la sala lo requiera.
7. Entra en la zona de meta para solicitar la victoria o continuar a otra escena, según su configuración.

## 4. Salud, daño y estado crítico

La salud comienza en el máximo configurado (`100` puntos por defecto). Los enemigos, proyectiles y peligros pueden reducirla; los botiquines pueden recuperarla. Al bajar de 30 % se activa el estado crítico: el juego notifica el cambio y el jugador recibe una reducción de velocidad (0,7× por defecto). Al recuperar salud hasta 30 % o más, el estado crítico termina.

La lógica publica eventos para comunicar los cambios de salud y la muerte:

```csharp
public event Action<float> OnHealthChanged;
public event Action OnCriticalStateEnter;
public event Action OnCriticalStateExit;
public event Action OnDeath;

currentHealth = Mathf.Max(0f, currentHealth - damageAmount);
OnHealthChanged?.Invoke(currentHealth / maxHealth);
if (currentHealth <= 0f)
    Die();
```

Fragmento de `Assets/Scripts/Core/HealthSystem.cs`. La interfaz se suscribe a estos eventos para actualizar la barra y el GameManager utiliza la muerte para gestionar los reinicios.

## 5. Enemigos, comportamientos y acciones

- **Patrulla y persecución:** los enemigos pueden recorrer puntos de patrulla y perseguir al jugador al entrar en su radio de detección.
- **Ataque a distancia:** si está habilitado y el jugador entra en rango, el enemigo dispara un proyectil con daño y enfriamiento configurables.
- **Contacto:** algunos enemigos infligen daño mientras el jugador permanece en contacto, respetando un tiempo de espera entre impactos.
- **Oleadas:** al entrar en el área correspondiente puede iniciarse una secuencia. La siguiente oleada comienza al derrotar la actual; la última puede activar al jefe.
- **Jefe:** su salud se notifica a la interfaz y el controlador puede cambiar de fase según el porcentaje de salud.
- **Acciones del jugador:** moverse, saltar, atacar cuerpo a cuerpo y disparar si tiene un arma. El arma puede ser de disparo individual o en ráfaga según sus ajustes.

Ejemplo del comportamiento de patrulla/persecución en `Assets/Scripts/Enemies/EnemyAI.cs`:

```csharp
bool chasing = CanChasePlayer();
Vector2 targetPosition;
float speed;

if (chasing && player != null)
{
    targetPosition = player.position;
    speed = chaseSpeed;
}
else
{
    targetPosition = waypoints[currentWaypointIndex].position;
    speed = patrolSpeed;
}

rb.linearVelocity = new Vector2(direction.x * speed, rb.linearVelocity.y);
```

## 6. Eventos del juego

Los eventos permiten que el GameManager, la interfaz y otros componentes reaccionen sin tener que compartir directamente toda su lógica. Entre los eventos implementados se encuentran:

| Evento | Emisor | Efecto esperado |
|---|---|---|
| `OnHealthChanged` | `HealthSystem` | Actualizar la salud mostrada. |
| `OnCriticalStateEnter` / `OnCriticalStateExit` | `HealthSystem` | Activar o quitar el estado crítico. |
| `OnDeath` | `HealthSystem` | Gestionar la muerte y el reinicio del jugador o del enemigo. |
| `OnScoreChanged` | `GameManager` | Actualizar el puntaje del HUD. |
| `OnRebootsChanged` | `GameManager` | Actualizar los intentos restantes. |
| `OnGameOver` / `OnVictory` | `GameManager` | Mostrar el panel de fin correspondiente. |
| `OnWaveStarted` / `OnAllWavesCleared` | `WaveManager` | Informar del progreso de oleadas. |

Ejemplo de actualización de puntaje mediante evento:

```csharp
public event Action<int> OnScoreChanged;

public void AddScore(int amount)
{
    score += amount;
    OnScoreChanged?.Invoke(score);
}
```

Fragmento de `Assets/Scripts/Core/GameManager.cs`.

## 7. Colisiones e interacciones

La interacción depende de los colliders configurados en la escena. Los triggers suelen detectar entradas del jugador; los proyectiles y ataques aplican daño a objetos que tengan `HealthSystem`.

Ejemplo de una zona de meta que responde cuando entra el jugador:

```csharp
private void OnTriggerEnter2D(Collider2D other)
{
    if (triggered || !other.CompareTag("Player")) return;
    // Comprueba llaves y solicita victoria o cambio de escena.
}
```

Fragmento de `Assets/Scripts/Core/GoalZone.cs`.

Otros ejemplos:

- `Hazard` aplica daño mientras el jugador permanece en el trigger.
- `Bullet` aplica daño al entrar en un trigger con `HealthSystem`.
- `EnemyHealth` detecta el contacto del jugador para infligir daño periódico.
- `Pickup` y los fragmentos de llave se recogen al entrar en su zona de trigger.
- `FallDeathZone` solicita un reinicio cuando detecta al jugador fuera del escenario.

## 8. Puntaje y objetos coleccionables

Los objetos `Pickup` suman el valor configurado y pueden recuperar salud. Los valores se ajustan en el Inspector; el puntaje actual se mantiene en `GameManager` y se notifica a la interfaz.

```csharp
gm.MarkPickupCollected(PickupId);
AudioManager.Instance?.PlayPickup();
gm.AddScore(scoreValue);

if (healAmount > 0f)
    health?.Heal(healAmount);
```

Fragmento de `Assets/Scripts/Core/Pickup.cs`.

El proyecto también contempla fragmentos de llave, llaves especiales y llave de jefe. Hay cinco fragmentos de acceso definidos como cantidad objetivo. Algunas puertas o metas pueden requerir una llave concreta; el requisito depende de la configuración de cada objeto en la escena.

## 9. Oportunidades, intentos y puntos de control

El GameManager comienza con tres reinicios disponibles por defecto (`maxReboots`). Al morir el jugador:

- Si quedan reinicios, consume uno, restaura la salud y reposiciona al jugador en el punto de control o en el inicio.
- Al caer al vacío, la siguiente reaparición se dirige al inicio de la zona.
- Si no quedan reinicios, se activa el estado `GameOver`.

Fragmento de `Assets/Scripts/Core/GameManager.cs`:

```csharp
if (reboots > 0)
{
    reboots--;
    OnRebootsChanged?.Invoke(reboots);
    playerController?.RespawnAt(respawnPosition);
    healthSystem?.SetHealth(1f);
    TransitionToState(GameState.Playing);
}
else
{
    OnGameOver?.Invoke();
    TransitionToState(GameState.GameOver);
}
```

Los puntos de control guardan la posición de reaparición y solicitan guardar el progreso. El contenido exacto que persiste depende de `SaveSystem` y del flujo de escena.

## 10. Interfaz y estados

El HUD puede mostrar salud, puntaje, reinicios, arma y mensajes de tutorial. El estado crítico aplica efectos visuales; el menú de terminal pausa el tiempo y bloquea el control; las cinemáticas también pueden bloquearlo. `GameOver` y `Victory` muestran paneles de fin y detienen la música.

## 11. Consejos de juego

- Evita permanecer sobre peligros y cerca de enemigos que atacan al contacto.
- Conserva salud antes de entrar a una oleada o arena de jefe.
- Aprovecha el doble salto para superar plataformas, siempre que la escena permita el salto.
- Usa ataques cercanos sin arma; recoge un arma para habilitar disparos.
- Activa puntos de control antes de explorar zonas de riesgo.
- Revisa los mensajes de acceso y reúne llaves si una puerta o meta está bloqueada.

---

## Referencias de implementación

- `Assets/Scripts/Player/PlayerController.cs`
- `Assets/Scripts/Core/HealthSystem.cs`
- `Assets/Scripts/Core/GameManager.cs`
- `Assets/Scripts/Core/UIManager.cs`
- `Assets/Scripts/Core/Pickup.cs`
- `Assets/Scripts/Core/GoalZone.cs`
- `Assets/Scripts/Enemies/EnemyAI.cs`
- `Assets/Scripts/Enemies/EnemyHealth.cs`
- `Assets/Scripts/Core/WaveManager.cs`
- `Assets/Settings/InputSystem_Actions.inputactions`
