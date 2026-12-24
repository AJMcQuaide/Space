using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    Camera cam;
    public Camera Cam { get { return cam; } }

    /// <summary>
    /// The position of the camera tracked object
    /// </summary>
    [SerializeField]
    Vector3 target;
    public Vector3 Target { get { return target; } set { target = value; } }

    SpaceController sc;

    /// <summary>
    /// A reference to the CelestialBody that is tracked or was last tracked
    /// </summary>
    [SerializeField]
    CelestialBody cameraTrackedObject;
    public CelestialBody CameraTrackedObject
    {
        get { return cameraTrackedObject; } 
        set
        {
            if (value != cameraTrackedObject)
            {
                //If switching from null to a Celestial Body
                if (value != null)
                {
                    cameraTrackedObject = value;
                    cameraTrackedObject.Selected = true;
                }
                //If switching from Celestial Body to null
                else
                {
                    cameraTrackedObject.Selected = false;
                    cameraTrackedObject = value;
                }
            }
        }
    }

    bool trackObject;
    /// <summary>
    /// If the camera is tracking an object
    /// </summary>
    public bool TrackObject
    {
        get { return trackObject; }
        set
        {
            if (value != trackObject)
            {
                trackObject = value;
            }
        }
    }

    /// <summary>
    /// Camera radius/distance target from focus target
    /// </summary>
    float camDistance = 0;
    public float CamDistance { get { return camDistance; } }

    /// <summary>
    /// Camera radius/distance target from focus target smoothed
    /// </summary>
    float camDistanceSmooth = 0;

    [SerializeField, Range(0f, 1f)]
    float zoomSensativity;
    [SerializeField, Range(1f, 10f)]
    float rotateSensativity;
    readonly float rotateModifier = 0.0005f;
    [SerializeField, Range(0, 90f)]
    float verticalRotationMax;

    /// <summary>
    /// The 2d mouse drag input per frame, that is then turned into the 3d orbit Vector3
    /// </summary>
    Vector2 camPosInput = Vector2.zero;

    Vector3 pickPos;

    [SerializeField]
    Highlighter objectHighlight;
    public Highlighter ObjectHighlight { get { return objectHighlight; } }

    GameObject picked;
    public GameObject Picked { get { return picked; } set { picked = value; } }

    Inspector inspector;
    public Inspector Inspector
    {
        get
        {
            if (inspector == null)
            {
                inspector = UIController.Instance.Inspector;
            }
            return inspector;
        }
    }

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam == null) { Debug.LogWarning("No camera"); }
        if (camDistance == 0f) camDistance = 5f;
        camDistanceSmooth = camDistance;

        //Set the camera to Vector3.zero by default
        target = Vector3.zero;

        if (objectHighlight ==  null)
        {
            objectHighlight = FindAnyObjectByType<Highlighter>();
            Debug.Log("Found missing objectHighlighter in " + GetType());
        }
        sc = SpaceController.Instance;

        //Hide the Inspector
        Inspector.gameObject.SetActive(false);
    }

    private void Update()
    {
        CameraDistance();
        SetPickPos();

        //Go to object when clicked on specified layer (Celestial Body)
        Picked = Picking(1 << 6);

        //Select Celestial Body and track
        if (Mouse.current.leftButton.wasPressedThisFrame && Picked != null && SpaceController.Instance.ObjectManipulation.IsDragging == false)
        {
            SelectCelestialBody();
        }

        //Un-select Celestial Body
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            cameraTrackedObject.Selected = false;
            cameraTrackedObject = null;
            Inspector.InspectorRunning = false;
            Inspector.gameObject.SetActive(false);
        }

        //Track the object with the camera
        if (CameraTrackedObject != null && TrackObject)
        {
            Target = CameraTrackedObject.transform.position;
        }

        //Set Position and Rotation for camera (In Update - positioning celestial bodies are in Fixed Update (earlier))
        transform.position = target + CameraOrbitPos();
        Quaternion targetRot = Quaternion.LookRotation(target - transform.position, Vector3.up);
        transform.rotation = targetRot;
    }

    Vector3 CameraOrbitPos()
    {
        if (Mouse.current.middleButton.isPressed)
        {
            camPosInput -= rotateModifier * rotateSensativity * Inputs.Instance.MouseMoveInput.ReadValue<Vector2>();
            float yMax = verticalRotationMax * Mathf.Deg2Rad;
            camPosInput.y = Mathf.Clamp(camPosInput.y, -yMax, yMax);
        }

        float x = camDistanceSmooth * Mathf.Cos(camPosInput.y) * Mathf.Cos(camPosInput.x);
        float y = camDistanceSmooth * Mathf.Sin(camPosInput.y);
        float z = camDistanceSmooth * Mathf.Cos(camPosInput.y) * Mathf.Sin(camPosInput.x);
        Vector3 orbit = new(x, y, z);

        return orbit;
    }

    /// <summary>
    /// Return a range between 0 and 1
    /// </summary>
    /// <param name="min"></param>
    /// <param name="max"></param>
    /// <param name="current"></param>
    /// <returns></returns>
    public float NormalizeFloat(float min, float max, float current)
    {
        return (current - min) / (max - min);
    }

    /// <summary>
    /// Shoot a ray from this camear's designated pick position, and return the object on the given layer.
    /// Also returns the picked objects normalized local hit position from the raycast
    /// </summary>
    public GameObject Picking(LayerMask mask, out Vector3 hitPos)
    {
        if (Physics.Raycast(transform.position, pickPos, out RaycastHit hit, cam.farClipPlane, mask))
        {
            //hitPos = hit.transform.InverseTransformPoint(hit.point).normalized;
            hitPos = hit.point - hit.transform.position;
            return hit.collider.gameObject;
        }
        else
        {
            hitPos = Vector3.zero;
            return null;
        }
    }

    /// <summary>
    /// Shoot a ray from this camear's designated pick position, and return the object on the given layer
    /// </summary>
    public GameObject Picking(LayerMask mask)
    {
        if (Physics.Raycast(transform.position, pickPos, out RaycastHit hit, cam.farClipPlane, mask))
        {
            return hit.collider.gameObject;
        }
        else
        {
            return null;
        }
    }

    /// <summary>
    /// Set this Camera Controller's pick position, the point at which the raycast starts from
    /// </summary>
    void SetPickPos()
    {
        //float near = cam.nearClipPlane;
        float far = cam.farClipPlane;
        float fov = Camera.VerticalToHorizontalFieldOfView(cam.fieldOfView, cam.aspect);

        //What is the width of the far plane or near plane and compare that to the width of the screensize?
        float farWidth = far * Mathf.Tan(Mathf.Deg2Rad * fov * 0.5f);
        float ratio = farWidth / Screen.width * 2f;

        float a = (Mouse.current.position.ReadValue().x - (Screen.width * 0.5f)) * ratio;
        float b = (Mouse.current.position.ReadValue().y - (Screen.height * 0.5f)) * ratio;
        Vector3 z = transform.forward * far;
        Vector3 y = transform.right * a;
        Vector3 x = transform.up * b;

        pickPos = x + y + z;
        //Debug.Log("raycast target: " +  total + " Mouse pos x: " + a + " Mouse pos y: " + b);
    }

    /// <summary>
    /// Camera distance from object
    /// </summary>
    /// <param name="sensitivity"></param>
    public void CameraDistance()
    {
        //Mouse wheel
        camDistance -= Inputs.Instance.MouseScrollInput.ReadValue<float>() * 0.006f;
        camDistance = Mathf.Clamp(camDistance, 2f, 20f);

        //Smooth the camera distance
        camDistanceSmooth = Mathf.Lerp(camDistanceSmooth, camDistance, zoomSensativity);
    }

    /// <summary>
    /// Select a Celestial Body to track
    /// </summary>
    void SelectCelestialBody()
    {
        CameraTrackedObject = Picked.GetComponent<CelestialBody>();
        TrackObject = true;
        AudioController.PlaySound(AudioController.Instance.PlanetFocusSound, 0.75f);

        //Set the rotation tool starting direction on clicking a celestial body
        if (sc.ObjectManipulation.MoveToolActive == false)
        {
            sc.ObjectManipulation.ReAlignDirectionTool();
        }
        //Set the position of the manipulation tool on click
        sc.ObjectManipulation.ReSetManipulationToolPosition();

        //Show the Inspector
        Inspector.gameObject.SetActive(true);

        //Show information in inspector about Celestial Body when clicked
        Inspector.PullInspectorValues();

        if (Inspector.InspectorRunning == false)
        {
            //Start coroutine to push position and rotation of Celestial Body to inspector when clicked
            Inspector.InspectorRunning = true;
            StartCoroutine(Inspector.UpdateInspector());
        }
    }
}
