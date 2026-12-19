using System.Collections;
using TMPro;
using UnityEngine;

public class Inspector : MonoBehaviour
{
    SpaceController sc;
    public SpaceController Sc
    {
        get
        {
            if (sc == null)
            {
                sc = SpaceController.Instance;

            }
            return sc;
        }
    }

    /// <summary>
    /// The name of the celestial body that the user has selected, as shown in the inspector
    /// </summary>
    [SerializeField]
    TMP_InputField nameText;

    //bool updateInspector = true;

    [SerializeField]
    TMP_InputField xPos;

    [SerializeField]
    TMP_InputField yPos;

    [SerializeField]
    TMP_InputField zPos;

    [SerializeField]
    TMP_InputField xRot;

    [SerializeField]
    TMP_InputField yRot;

    [SerializeField]
    TMP_InputField zRot;

    [SerializeField]
    TMP_InputField radiusText;

    [SerializeField]
    TMP_InputField massText;

    [SerializeField]
    TMP_Dropdown thisCelestialBodyDropdown;

    /// <summary>
    /// Allows or doesnt allow the inspector to run, meaning pull data from the selected Celestial Body
    /// </summary>
    bool inspectorRunning = false;
    public bool InspectorRunning
    {
        get {  return inspectorRunning; }
        set {  inspectorRunning = value; }
    }

    private void Awake()
    {
        //sc = SpaceController.Instance;
    }

    /// <summary>
    /// Update the inspector in the UI periodically
    /// </summary>
    /// <returns></returns>
    public IEnumerator UpdateInspector()
    {
        WaitForSeconds delay = new WaitForSeconds(0.2f);
        CelestialBody cb = Sc.Cc.CameraTrackedObject;
        Debug.LogWarning("Inspector Running");

        while (inspectorRunning == true && cb != null)
        {
            PullInspectorValues();
            Debug.LogWarning("Inspector cycle");
            yield return delay;
        }
        Debug.LogWarning("Inspector Ended");
        yield return null;
    }

    /// <summary>
    /// Push properties to the Celestial body, read from the data in the inspector
    /// </summary>
    public void PushInspectorValues()
    {
        CelestialBody cameraTracked = Sc.Cc.CameraTrackedObject;
        //Only modify the object if the game is paused, and if there is a Celestial Body to modify
        if (cameraTracked != null && Sc.InPlayMode == false)
        {
            Debug.Log("Push inspector data");

            CelestialBody dropdownSelection = Sc.GetCelestialBodyPrefab(thisCelestialBodyDropdown.value);
            if (cameraTracked.ThisCelestialBody != dropdownSelection.ThisCelestialBody)
            {
                CelestialBody newCB = Instantiate(Sc.GetCelestialBodyPrefab(thisCelestialBodyDropdown.value));
                newCB.Position = cameraTracked.Position;
                newCB.transform.position = cameraTracked.transform.position;
                newCB.Velocity = cameraTracked.Velocity;
                newCB.transform.rotation = cameraTracked.transform.rotation;

                Destroy(cameraTracked.gameObject);
                Debug.LogWarning(cameraTracked.name + " replaced with " + newCB.name);
            }

            //Set Name
            Sc.Cc.CameraTrackedObject.name = nameText.text;

            //Set position
            Vector3 pos = new Vector3(SpaceController.StringToFloat(xPos.text), SpaceController.StringToFloat(yPos.text), SpaceController.StringToFloat(zPos.text));
            cameraTracked.transform.position = pos;
            cameraTracked.Position = SpaceController.Vector3ToDouble3(cameraTracked.transform.position);

            //Set rotation
            Vector3 eulerAnglesInput = new Vector3(SpaceController.StringToFloat(xRot.text), SpaceController.StringToFloat(yRot.text), SpaceController.StringToFloat(zRot.text));
            Quaternion rot = Quaternion.Euler(eulerAnglesInput);

            //Set the manipulation tool to the input rotation
            Sc.ObjectManipulation.RotationTool.transform.rotation = rot;

            //Now that the rotation tool is pointed in the right direction, set the Celestial Body to match it
            cameraTracked.SetVelocityToManipulationForward(cameraTracked.Speed);

            //Set Radius
            cameraTracked.Radius = SpaceController.StringToFloat(radiusText.text);

            //Set Mass
            cameraTracked.Mass = SpaceController.StringToFloat(massText.text);

            //Start up Inspector pull values again
            inspectorRunning = true;
            StartCoroutine(UpdateInspector());
        }
        else
        {
            //The data was not pushed
            AudioController.PlaySound(AudioController.Instance.ErrorSound, 1f);
        }
    }

    /// <summary>
    /// Pull data into the inspector from the Celestial Body
    /// </summary>
    public void PullInspectorValues()
    {
        CelestialBody current = Sc.Cc.CameraTrackedObject;

        //Change Celestial Body if a diffrent one is selected in the dropdown menu
        if (current != null && current.GhostMode == false)
        {
            //Update the inspector Celestial Body dropdown to show the selected Celestial Body
            //Add and remove the listener so that programatically changing the value doesnt trigger the method which pauses the updating of the Inspector
            thisCelestialBodyDropdown.onValueChanged.RemoveListener(OnInputFieldSelected);
            thisCelestialBodyDropdown.value = (int)current.ThisCelestialBody;
            thisCelestialBodyDropdown.onValueChanged.AddListener(OnInputFieldSelected);
            thisCelestialBodyDropdown.RefreshShownValue();

            nameText.text = current.name;
            radiusText.text = current.Radius.ToString("F0");
            massText.text = current.Mass.ToString("e3");

            //Pull position
            xPos.text = current.transform.position.x.ToString("F2");
            yPos.text = current.transform.position.y.ToString("F2");
            zPos.text = current.transform.position.z.ToString("F2");

            //Pull rotation
            //Vector3 dir = Sc.ObjectManipulation.RotationTool.transform.forward;
            Vector3 dir = new Vector3((float)current.Velocity.x, (float)current.Velocity.y, (float)current.Velocity.z).normalized;
            if (dir.sqrMagnitude > 0f)
            {
                Quaternion rot = Quaternion.LookRotation(dir);
                Vector3 euler = new Vector3(rot.eulerAngles.x, rot.eulerAngles.y, rot.eulerAngles.z);
                xRot.text = euler.x.ToString("F0");
                yRot.text = euler.y.ToString("F0");
                zRot.text = euler.z.ToString("F0");
            }
            else
            {
                xRot.text = "0";
                yRot.text = "0";
                zRot.text = "0";
            }
        }
    }

    /// <summary>
    /// Called when you click on an inspector input field
    /// </summary>
    /// <param name="text"></param>
    /// <param name="start"></param>
    /// <param name="end"></param>
    public void OnInputFieldSelected(string text, int start, int end)
    {
        if (Sc.InPlayMode == false)
        {
            inspectorRunning = false;
            //Debug.LogWarning("Input field SELECTED: " + text + " start: " + start + " end: " + end);
        }
    }

    /// <summary>
    /// Called when you click on a dropdown input field
    /// </summary>
    /// <param name="start"></param>
    public void OnInputFieldSelected(int start)
    {
        if (Sc.InPlayMode == false)
        {
            inspectorRunning = false;
            //Debug.LogWarning("Dropdown SELECTED: start: " + start);
        }
    }

    ///// <summary>
    ///// Called when you click off of an inspector input field
    ///// </summary>
    ///// <param name="text"></param>
    ///// <param name="start"></param>
    ///// <param name="end"></param>
    //public void OnInputFieldDeSelected()
    //{
    //    inspectorInputFieldSelected = false;

    //    //Start the coroutine which pulls inspector data once you de select
    //    //If you clicked inside of a inspector field, but didnt click 'Update' new pulled data overwrites your input
    //    StartCoroutine(UpdateInspector());
    //}

    private void OnEnable()
    {
        //Name
        nameText.onTextSelection.AddListener(OnInputFieldSelected);

        //Position
        xPos.onTextSelection.AddListener(OnInputFieldSelected);

        yPos.onTextSelection.AddListener(OnInputFieldSelected);

        zPos.onTextSelection.AddListener(OnInputFieldSelected);

        //Rotate
        xRot.onTextSelection.AddListener(OnInputFieldSelected);

        yRot.onTextSelection.AddListener(OnInputFieldSelected);

        zRot.onTextSelection.AddListener(OnInputFieldSelected);

        //Radius
        radiusText.onTextSelection.AddListener(OnInputFieldSelected);

        //Mass
        massText.onTextSelection.AddListener(OnInputFieldSelected);

        //Celestial Body Dropdown manu
        thisCelestialBodyDropdown.onValueChanged.AddListener(OnInputFieldSelected);
    }

    private void OnDisable()
    {
        //Name
        nameText.onTextSelection.RemoveListener(OnInputFieldSelected);

        //Position
        xPos.onTextSelection.RemoveListener(OnInputFieldSelected);

        yPos.onTextSelection.RemoveListener(OnInputFieldSelected);

        zPos.onTextSelection.RemoveListener(OnInputFieldSelected);

        //Rotate
        xRot.onTextSelection.RemoveListener(OnInputFieldSelected);

        yRot.onTextSelection.RemoveListener(OnInputFieldSelected);

        zRot.onTextSelection.RemoveListener(OnInputFieldSelected);

        //Radius
        radiusText.onTextSelection.RemoveListener(OnInputFieldSelected);

        //Mass
        massText.onTextSelection.RemoveListener(OnInputFieldSelected);

        //Celestial Body Dropdown manu
        thisCelestialBodyDropdown.onValueChanged.RemoveListener(OnInputFieldSelected);
    }
}
