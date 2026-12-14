# NPC Controlado mediante Máquina de Estados Finitos (FSM) en Unity

Demostración funcional desarrollada en **Unity 6** que implementa el comportamiento autónomo de un personaje no jugador (`NPC_Guardia`) mediante una **Máquina de Estados Finitos (FSM)** en C#, haciendo uso de **corrutinas** para temporizaciones y **NavMesh** para el desplazamiento y evasión de obstáculos.

---

## Diagrama de la Máquina de Estados

```mermaid
stateDiagram-v2
    [*] --> Patrullar
    Patrullar --> Perseguir : distancia <= rangoDeteccion (8m)
    Perseguir --> Patrullar : distancia > rangoDeteccion (8m)
    Perseguir --> Atacar : distancia <= rangoAtaque (2.2m)
    Atacar --> Perseguir : distancia > rangoAtaque (2.2m)
```

---

## Funcionamiento de los Estados y Transiciones

La arquitectura está centralizada en el script `ControladorNPC.cs` mediante un enumerado (`EstadoNPC`) y un método `CambiarEstado()` que gestiona la entrada a cada estado y detiene cualquier corrutina activa del estado anterior para evitar solapamientos.

### Estados implementados

1. **Patrullar (Estado inicial)**
   * **Comportamiento:** El NPC recorre de forma cíclica una lista de puntos de control (*waypoints*) distribuidos por el escenario a velocidad moderada (`3 m/s`) utilizando `NavMeshAgent`. Mantiene su material rojo original.
   * **Uso de corrutinas:** Al llegar a cada punto (`remainingDistance <= 0.4f`), ejecuta la corrutina `EsperarYContinuarPatrulla()`, que detiene al guardia durante `1.5 segundos` antes de calcular la ruta hacia el siguiente *waypoint*.

2. **Perseguir**
   * **Comportamiento:** El NPC incrementa su velocidad (`5.2 m/s`) y actualiza continuamente su destino hacia la posición del jugador (`Tag: Player`), rodeando los obstáculos del escenario gracias a la malla de navegación (*NavMesh Surface*).

3. **Atacar**
   * **Comportamiento:** El NPC detiene su desplazamiento (`agente.isStopped = true`), rota suavemente sobre el eje Y para orientarse hacia el jugador y cambia el color de su material (`colorAtaque`) como indicador visual de combate, restaurando su color rojo original al salir del estado.
   * **Uso de corrutinas:** Lanza la corrutina `EjecutarAtaque()`, que ejecuta ataques periódicos en consola aplicando un tiempo de recarga (*cooldown*) de `1.2 segundos` entre golpes.

### Condiciones de transición

| Estado Origen | Estado Destino | Condición de Transición | Justificación |
| :--- | :--- | :--- | :--- |
| **Patrullar** | **Perseguir** | `distancia <= rangoDeteccion` (`8 m`) | El jugador entra en el radio de alerta del guardia. |
| **Perseguir** | **Patrullar** | `distancia > rangoDeteccion` (`8 m`) | El jugador logra escapar fuera del alcance de detección; el guardia retoma su ronda. |
| **Perseguir** | **Atacar** | `distancia <= rangoAtaque` (`2.2 m`) | El guardia alcanza distancia cuerpo a cuerpo y se detiene para atacar. |
| **Atacar** | **Perseguir** | `distancia > rangoAtaque` (`2.2 m`) | El jugador se aleja del alcance de golpeo, pero sigue dentro del radio de detección. |

---

## Estructura del Proyecto y Controles

* **`Assets/Scenes/Escena1.unity`**: Escenario de pruebas con obstáculos estáticos, `NavMesh Surface` horneado, 4 puntos de patrulla, jugador y NPC.
* **`Assets/Scripts/ControladorNPC.cs`**: Lógica de la FSM, transiciones, corrutinas, control del `NavMeshAgent`, feedback visual y *Gizmos* de depuración en escena.
* **`Assets/Scripts/MovimientoJugador.cs`**: Controlador de desplazamiento para el jugador mediante `CharacterController`.

### Controles de prueba
* **Mover al jugador:** `W A S D` o **Flechas de dirección**.
* **Depuración visual:** Seleccionando `NPC_Guardia` en la *Hierarchy* durante la ejecución se visualiza en el *Inspector* el estado activo en tiempo real y en la vista *Scene* los radios de detección (amarillo) y ataque (rojo).