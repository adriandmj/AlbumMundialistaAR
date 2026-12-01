using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// Lectura unificada de toque (teléfono) o clic (editor) con el Input System.
public static class EntradaTactil
{
    public static bool Presionado(out Vector2 posicion) => Leer(b => b.wasPressedThisFrame, out posicion);
    public static bool Sostenido(out Vector2 posicion)  => Leer(b => b.isPressed, out posicion);
    public static bool Soltado(out Vector2 posicion)    => Leer(b => b.wasReleasedThisFrame, out posicion);

    static bool Leer(Func<ButtonControl, bool> condicion, out Vector2 posicion)
    {
        var pantalla = Touchscreen.current;
        if (pantalla != null && condicion(pantalla.primaryTouch.press))
        {
            posicion = pantalla.primaryTouch.position.ReadValue();
            return true;
        }

        var raton = Mouse.current;
        if (raton != null && condicion(raton.leftButton))
        {
            posicion = raton.position.ReadValue();
            return true;
        }

        posicion = default;
        return false;
    }
}
