using UnityEngine;

namespace LawnEmpire.Input
{
    public interface IMovementInputSource
    {
        Vector2 ReadMovement();
    }
}
