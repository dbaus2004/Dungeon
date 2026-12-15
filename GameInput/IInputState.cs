using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework;
namespace Dungeon.Input;
public interface IInputState
{
    Point MousePosition { get; }
    bool IsLeftMouseButtonPressed();
    bool IsNewLeftMouseButtonPress();
    bool IsMiddleMouseButtonPressed();
    bool IsNewMiddleMouseButtonPress();
    bool IsRightMouseButtonPressed();
    bool IsNewRightMouseButtonPress();
    int ScrollWheelDelta { get; }
    bool IsKeyPressed(Keys key);
    bool IsNewKeyPress(Keys key);
    bool IsButtonPressed(Buttons button, PlayerIndex? controllingPlayer, out PlayerIndex playerIndex);
    bool IsNewButtonPress(Buttons button, PlayerIndex? controllingPlayer, out PlayerIndex playerIndex);
}