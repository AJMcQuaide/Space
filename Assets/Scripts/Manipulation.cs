using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Mathematics;

/// <summary>
/// For manipulation of game objects in runtime
/// </summary>
public class Manipulation : MonoBehaviour
{
    /// <summary>
    /// Size of the manipulation tool on screen
    /// </summary>
    readonly float sizeOfTool = 5f;

    [SerializeField]
    GameObject moveTool;
    public GameObject MoveTool {  get { return moveTool; } }

    [SerializeField]
    GameObject rotationTool;
    public GameObject RotationTool { get { return rotationTool; } }

    Vector3Variable rotationAxis = null;

    [SerializeField, Range(1f, 10f)]
    float moveSensativity;
    readonly float moveMultipier = 0.00007f;

    [SerializeField, Range(1f, 10f)]
    float rotateSensativity;
    readonly float rotateMultiplier = 0.05f;

    Vector3 normalScale = new(1f, 1f, 1f);
    Vector3 increasedScale = new(1.25f, 1.25f, 1.25f);

    bool isDragging = false;
    public bool IsDragging { get { return isDragging; } }

    /// <summary>
    /// Change between move tool and rotation tool
    /// </summary>
    bool moveToolActive = true;
    public bool MoveToolActive
    {
        get { return moveToolActive; }
        set { moveToolActive = value; }
    }

    GameObject picked;
    /// <summary>
    /// Stores the current picked object
    /// </summary>
    public GameObject Picked
    {
        get { return picked; }
        set 
        {
            if (value != picked && IsDragging == false)
            {
                if (value != null)
                {
                    if (picked != null)
                    {
                        picked.transform.localScale = normalScale;
                    }
                    picked = value;
                    picked.transform.localScale = increasedScale;
                }
                else
                {
                    picked.transform.localScale = normalScale;
                    picked = value;
                }
            }
        }
    }

    /// <summary>
    /// The hit location the Picking tool, updated every frame as an output of the Picking tool
    /// </summary>
    Vector3 clickPoint;

    /// <summary>
    /// The hit location the Picking tool, frozen when you initially click the mouse on the obejct and not updated until clicking again
    /// </summary>
    Vector3 initialClickPoint;

    /// <summary>
    /// The target position of the manipulation too, usually a celestial body
    /// </summary>
    Transform target;

    SpaceController sc;

    private void Awake()
    {
        sc = SpaceController.Instance;
    }

    void Start()
    {
        HideTools();
    }

    void Update()
    {
        Picked = sc.Cc.Picking(1 << 7, out clickPoint);
        KeepApparentSizeOnScreen();

        if (SpaceController.Instance.InPlayMode == false)
        {
            if (isDragging)
            {
                //Set the position of the manipulation tool to the target transform position
                transform.position = target.position;

                //Drag and rotation modes
                if (MoveToolActive)
                {
                    DragObject();
                }
                else
                {
                    RotateObject();
                }
            }
            //If you click, and the camera is tracking an object, and the game is paused or stopped
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                //Check if there is a picked manipulation tool object if the tool is visible
                if (Picked != null)
                {
                    isDragging = true;
                    //Stop the camera from tracking the object on drag to reposition
                    sc.Cc.TrackObject = false;
                    //Grab the clicked location once there is a click
                    initialClickPoint = clickPoint;
                }
                //Check if there is a picked celestial body which can show/hide the manipulation tools
                else if (sc.Cc.Picked != null)
                {
                    if (MoveToolActive)
                    {
                        ShowMoveTool();
                    }
                    else
                    {
                        ShowDirectionTool();
                        //Note: In CameraController, when a Celesital Body is clicked, the manipulation tool is rotated to match the object
                    }
                }
                //If not picking up an object, or clicking outside of one, then hide the manipulation tools
                else
                {
                    HideTools();
                }
            }
            //Any click release cancels dragging operation
            else if (Mouse.current.leftButton.wasReleasedThisFrame)
            {
                //if (moveToolActive == false)
                //{
                //    //Update the velocity of the celestiabl body after using rotation tool
                //    sc.Cc.CameraTrackedObject.ResetVelocity();
                //}
                isDragging = false;
                rotationAxis = null;
            }
        }
        else
        {
            HideTools();
        }
    }

    /// <summary>
    /// Keep the aparent size of the object the same regardless of camera distance
    /// </summary>
    public void KeepApparentSizeOnScreen()
    {
        float distance = (transform.position - sc.Cc.transform.position).magnitude;
        float scale = distance / sizeOfTool;
        transform.localScale = new Vector3(scale, scale, scale);
    }

    /// <summary>
    /// Hide the mesh renderer(s) for this object
    /// </summary>
    void ShowObject(bool show, GameObject objectToHide)
    {
        objectToHide.SetActive(show);
    }

    /// <summary>
    /// Move the object based the movement of the mouse compared to the manipulation axis
    /// </summary>
    void DragObject()
    {
        float dot = MouseDragAngleDotProduct(picked.transform.localPosition);
        if (dot != 0)
        {
            //Drag the object based on the dot product (drag direction vs the tool's arrow), and the direction the arrow points (it's local space locations)
            Vector3 move = sc.Cc.CamDistance * dot * moveMultipier * moveSensativity * Picked.transform.localPosition.normalized;

            CelestialBody cb = sc.Cc.CameraTrackedObject;

            cb.transform.position += move;
            cb.Position += new double3((double)move.x, (double)move.y, (double)move.z);
            cb.PreviousPosition = new Vector3((float)cb.Position.x, (float)cb.Position.y, (float)cb.Position.z);
        }
    }

    /// <summary>
    /// Compare the angle of the mouse drag, to the 'flattened' local Vector of the object, and return the dot product
    /// </summary>
    /// <param name="mousePos"></param>
    float MouseDragAngleDotProduct(Vector3 mousePos)
    {
        //The local vector3 is projected onto the camera plane, the projection still exists in 3D space so it moves around with the camera
        Vector3 project = Vector3.ProjectOnPlane(mousePos, sc.Cc.Cam.transform.forward).normalized;

        //The projection is transformed local to the camera space
        Vector3 projectTransform = sc.Cc.Cam.transform.InverseTransformDirection(project);

        //Flatten the Vector to make it 2D
        Vector2 projectTransform2D = new(projectTransform.x, projectTransform.y);

        //Compare the click and drag of the mouse, to the axis to see if you are dragging in the direction of the axis or not
        return Vector2.Dot(Inputs.Instance.MouseMoveInput.ReadValue<Vector2>(), projectTransform2D);
    }

    /// <summary>
    /// Rotate the manipulation rotation tool by clicking and dragging, then, update the Celestial Body's velocity to match
    /// </summary>
    void RotateObject()
    {
        //Create cross product from camera foward, hitPos, and the output goes into the method.
        Vector3 cross = Vector3.Cross(sc.Cc.transform.forward, initialClickPoint).normalized;
        //Get the rotation vector stored in the picked object
        if (rotationAxis == null)
        {
            rotationAxis = picked.GetComponent<Vector3Variable>();
        }

        ///Start The following code is designed to make sure the rotation rings pull in the intended direction in all viewpoints or orientations
        //The dot product that helps get the right orientiaton, so that pushing/pulling goes in the right direction
        float orientation = Vector3.Dot(sc.Cc.transform.forward, Picked.transform.up);
        float flipOrientation = orientation < 0 ? 1 : -1;
        //Only the "Y" ring needs fliped opposite of the others
        if (rotationAxis.Value == Vector3.up)
        {
            flipOrientation = -flipOrientation;
        }
        ///End

        //The local click position on the object, compared to mouse drag
        float dot = MouseDragAngleDotProduct(cross);

        //Rotate the object based on the vector3 information stored in the object, in this case it stores rotation information for X, Y, and Z
        Vector3 rotation = dot * flipOrientation * rotateMultiplier * rotateSensativity * rotationAxis.Value;

        //rotationTool.transform.Rotate(rotation);
        rotationTool.transform.Rotate(rotation);

        //Update the velocity of the celestial body after using rotation tool
        sc.Cc.CameraTrackedObject.SetVelocityToManipulationForward(sc.Cc.CameraTrackedObject.Speed);
    }

    /// <summary>
    /// Switch to MoveTool mode
    /// </summary>
    public void ShowMoveTool()
    {
        ShowObject(true, MoveTool);
        ShowObject(false, RotationTool);
        ReSetManipulationToolPosition();
        MoveToolActive = true;
    }

    /// <summary>
    /// Switch to DirectionTool mode
    /// </summary>
    public void ShowDirectionTool()
    {
        ShowObject(false, MoveTool);
        ShowObject(true, RotationTool);
        ReSetManipulationToolPosition();
        ReAlignDirectionTool();
        MoveToolActive = false;
    }

    /// <summary>
    /// Hide all manipulation tools
    /// </summary>
    public void HideTools()
    {
        ShowObject(false, MoveTool);
        ShowObject(false, RotationTool);
    }

    /// <summary>
    /// Align the direction tool with the object that was selected
    /// </summary>
    public void ReAlignDirectionTool()
    {
        //Set the direction tool to the direction (velocity) of the celestial body the camera is tracking
        CelestialBody cb = sc.Cc.CameraTrackedObject;

        if (cb != null)
        {
            Vector3 cbDirection = new((float)cb.Velocity.x, (float)cb.Velocity.y, (float)cb.Velocity.z);
            if (cbDirection.sqrMagnitude > 0)
            {
                Quaternion look = Quaternion.LookRotation(cbDirection.normalized, Vector3.up);
                rotationTool.transform.rotation = look;
            }
        }
    }

    /// <summary>
    /// Set the location of the manipulation tool to the new camera tracked celestial body
    /// </summary>
    public void ReSetManipulationToolPosition()
    {
        if (sc.Cc.CameraTrackedObject != null)
        {
            //Cache the target transform
            target = sc.Cc.CameraTrackedObject.transform;

            //Set the manipulation tool position initially
            transform.position = target.position;
        }
    }
}
