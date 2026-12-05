using UnityEngine;

// Sits on the baked "Device" object in the scene (made by Haunted Pet > Bake Device Into Scene).
// When it exists, the game uses these real scene objects instead of building new ones, so
// anything you move, scale or recolor in the Scene view is what you see in Play and in the build.
public class DeviceRefs : MonoBehaviour
{
    [Header("Scene objects the game drives")]
    public Camera cam;
    public Renderer background;
    public Transform body;
    public Transform wingL, wingR;
    public Renderer screen;
    public Transform[] buttons = new Transform[3];
    public Renderer shell;
}
