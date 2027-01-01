using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NullshapesScript : MonoBehaviour {

    public KMAudio audio;
    public KMBombModule module;
    public KMSelectable voidSelectable;
    KMAudio.KMAudioRef sequenceMusic;

    public Transform moduleObjectTransform;
    public GameObject moduleBackgroundObject;
    public GameObject voidLightObject;
    public GameObject particleObject;
    public GameObject[] stateIndicatorObjects;
    public Transform correctIndicatorObjectsTransform;
    public GameObject[] correctIndicatorObjects;
    public GameObject arrowObject;
    public Transform[] arrow3Transforms;
    public Transform[] arrow4Transforms;
    public Transform[] arrow5Transforms;
    public Material[] moduleMaterials;
    Material[] localModuleMaterials = new Material[2];
    Coroutine flickerCoroutine;
    Coroutine spawnParticlesCoroutine;

    string[] shapeNames = { "Square", "Equilateral Triangle", "Rectangle", "Heart", "Right Triangle", "Pentagon", "Trapezoid", "Crescent" };
    int[] displayedShapes = new int[2];
    bool[][] gridCells =
    {
        new bool[4] { true, false, true, true },
        new bool[4] { false, true, true, false },
        new bool[4] { false, true, false, false },
        new bool[4] { true, false, true, false }
    };
    List<List<int>> gridMovements = new List<List<int>>();
    bool[] correctStates = new bool[3];
    bool animating;
    bool submitting;
    bool isWhite = true;
    bool willStrike;
    bool showingArrows;
    float correctIndicatorRotationAmount = 45f;

    static int moduleIdCounter = 1;
    int moduleId;
    private bool moduleSolved;

    void Awake()
    {
        moduleId = moduleIdCounter++;
        voidSelectable.OnInteract += delegate () { PressVoid(); return false; };
    }

    void Start()
    {
        for (int i = 0; i < 2; i++)
            localModuleMaterials[i] = new Material(moduleMaterials[i]);
        moduleBackgroundObject.GetComponent<MeshRenderer>().material = localModuleMaterials[0];
        voidLightObject.GetComponent<MeshRenderer>().material = localModuleMaterials[1];
        particleObject.GetComponentInChildren<MeshRenderer>().material = localModuleMaterials[1];
        MeshRenderer[] arrowRenderers = arrowObject.GetComponentsInChildren<MeshRenderer>();
        for (int i = 0; i < arrowRenderers.Length; i++)
            arrowRenderers[i].material = localModuleMaterials[0];
        for (int i = 0; i < 3; i++)
            stateIndicatorObjects[i].GetComponent<MeshRenderer>().material = localModuleMaterials[0];
        for (int i = 0; i < 3; i++)
            correctIndicatorObjects[i].GetComponent<MeshRenderer>().material = localModuleMaterials[0];
        for (int i = 0; i < 2; i++)
            displayedShapes[i] = Random.Range(0, 4);
        Debug.LogFormat("[Nullshapes #{0}] The light is emitting the shapes: {1} & {2}", moduleId, shapeNames[displayedShapes[0]], shapeNames[displayedShapes[1] + 4]);
        GenerateMovesAndGetCorrectStates();
        flickerCoroutine = StartCoroutine(FlickerVoidLight());
        spawnParticlesCoroutine = StartCoroutine(SpawnVoidLightParticles());
        StartCoroutine(RotateCorrectIndicators());
    }

    void PressVoid()
    {
        if (!moduleSolved && !animating)
        {
            if (!submitting)
            {
                animating = true;
                StopCoroutine(flickerCoroutine);
                StartCoroutine(SubmitTransition());
                sequenceMusic = audio.HandlePlaySoundAtTransformWithRef("void_music", moduleObjectTransform, false);
                Debug.LogFormat("[Nullshapes #{0}] Entering submission", moduleId);
            }
            else
            {
                animating = true;
                isWhite = !isWhite;
                StartCoroutine(SwitchColor());
            }
        }
    }

    void GenerateMovesAndGetCorrectStates()
    {
        int leftCoord = displayedShapes[1];
        int rightCoord = displayedShapes[0];
        for (int i = 0; i < 3; i++)
        {
            List<int> movements = new List<int>();
            string moveLogging = "";
            int numberOfMoves = Random.Range(3, 6);
            for (int j = 0; j < numberOfMoves; j++)
            {
                int move = Random.Range(0, 4);
                movements.Add(move);
                switch (move)
                {
                    case 0:
                        leftCoord--;
                        if (leftCoord < 0)
                            leftCoord = 1;
                        moveLogging += "Up Left";
                        break;
                    case 1:
                        rightCoord++;
                        if (rightCoord > 3)
                            rightCoord = 2;
                        moveLogging += "Up Right";
                        break;
                    case 2:
                        leftCoord++;
                        if (leftCoord > 3)
                            leftCoord = 2;
                        moveLogging += "Down Right";
                        break;
                    default:
                        rightCoord--;
                        if (rightCoord < 0)
                            rightCoord = 1;
                        moveLogging += "Down Left";
                        break;
                }
                if (j != numberOfMoves - 1)
                    moveLogging += ", ";
            }
            gridMovements.Add(movements);
            correctStates[i] = gridCells[leftCoord][rightCoord];
            Debug.LogFormat("[Nullshapes #{0}] The following arrows will be shown during submission for state {1}: {2}", moduleId, i + 1, moveLogging);
        }
        Debug.LogFormat("[Nullshapes #{0}] Expecting the following states in submission: {1}, {2}, {3}", moduleId, correctStates[0] ? "White" : "Black", correctStates[1] ? "White" : "Black", correctStates[2] ? "White" : "Black");
    }

    IEnumerator SubmitTransition()
    {
        float t = 0f;
        Vector3 oldScale = new Vector3(voidLightObject.transform.localScale.x, voidLightObject.transform.localScale.y, voidLightObject.transform.localScale.z);
        Vector3 newScale = new Vector3(0.13f, 0.13f, voidLightObject.transform.localScale.z);
        while (t < 1f)
        {
            yield return null;
            t += Time.deltaTime * 0.55f;
            voidLightObject.transform.localScale = Vector3.Lerp(oldScale, newScale, t);
        }
        flickerCoroutine = StartCoroutine(FlickerVoidLight());
        StartCoroutine(SubmitSequence());
        submitting = true;
        animating = false;
    }

    IEnumerator SubmitSequence()
    {
        bool[] submittedStates = new bool[3];
        for (int i = 0; i < 3; i++)
        {
            StartCoroutine(ShowHideIndicator(true, i, true));
            showingArrows = true;
            StartCoroutine(ShowHideArrows(i));
            yield return new WaitUntil(() => !showingArrows);
            submittedStates[i] = isWhite;
            if (submittedStates[i] != correctStates[i])
                willStrike = true;
            Debug.LogFormat("[Nullshapes #{0}] Submitted {1} for state {2}", moduleId, submittedStates[i] ? "White" : "Black", i + 1);
        }
        animating = true;
        submitting = false;
        for (int i = 0; i < 3; i++)
        {
            StartCoroutine(ShowHideIndicator(true, i, false));
            yield return new WaitForSeconds(0.2f);
        }
        for (int i = 0; i < 3; i++)
        {
            StartCoroutine(ShowHideIndicator(false, i, true));
            yield return new WaitForSeconds(0.2f);
        }
        int[] randomOrder = { 0, 1, 2 };
        randomOrder = randomOrder.Shuffle();
        for (int i = 0; i < 3; i++)
        {
            if (submittedStates[i] == correctStates[i])
                correctIndicatorObjects[randomOrder[i]].GetComponent<MeshRenderer>().material = moduleMaterials[2];
            else
                correctIndicatorObjects[randomOrder[i]].GetComponent<MeshRenderer>().material = moduleMaterials[3];
        }
        if (!willStrike)
            StopCoroutine(spawnParticlesCoroutine);
        yield return new WaitForSeconds(2.5f);
        if (willStrike)
        {
            sequenceMusic.StopSound();
            audio.PlaySoundAtTransform("void_strike", moduleObjectTransform);
            StartCoroutine(StrikeAnimation());
        }
        else
            StartCoroutine(SolveAnimation());
    }

    IEnumerator SolveAnimation()
    {
        float t = 0f;
        while (t < 1f)
        {
            yield return null;
            t += Time.deltaTime * 0.5f;
            correctIndicatorRotationAmount = Mathf.Lerp(45f, 900f, t);
        }
        StopCoroutine(flickerCoroutine);
        if (isWhite)
        {
            isWhite = false;
            StartCoroutine(SwitchColor());
        }
        t = 0f;
        Vector3 oldVoidLightScale = new Vector3(voidLightObject.transform.localScale.x, voidLightObject.transform.localScale.y, voidLightObject.transform.localScale.z);
        Vector3 newVoidLightScale = new Vector3(0, 0, voidLightObject.transform.localScale.z);
        Vector3 oldCorrectIndicatorsScale = new Vector3(correctIndicatorObjectsTransform.localScale.x, correctIndicatorObjectsTransform.localScale.y, correctIndicatorObjectsTransform.localScale.z);
        Vector3 newCorrectIndicatorsScale = new Vector3(0, correctIndicatorObjectsTransform.localScale.y, 0);
        while (t < 1f)
        {
            yield return null;
            t += Time.deltaTime * 0.55f;
            voidLightObject.transform.localScale = Vector3.Lerp(oldVoidLightScale, newVoidLightScale, t);
            correctIndicatorObjectsTransform.localScale = Vector3.Lerp(oldCorrectIndicatorsScale, newCorrectIndicatorsScale, t);
        }
        moduleSolved = true;
        animating = false;
        module.HandlePass();
        Debug.LogFormat("[Nullshapes #{0}] All submitted states were correct, module solved!", moduleId);
    }

    IEnumerator StrikeAnimation()
    {
        for (int i = 0; i < 20; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                if (!correctIndicatorObjects[j].activeSelf)
                    correctIndicatorObjects[j].SetActive(true);
                switch (Random.Range(0, 4))
                {
                    case 0:
                        correctIndicatorObjects[j].GetComponent<MeshRenderer>().material = localModuleMaterials[0];
                        break;
                    case 1:
                        correctIndicatorObjects[j].GetComponent<MeshRenderer>().material = moduleMaterials[2];
                        break;
                    case 2:
                        correctIndicatorObjects[j].GetComponent<MeshRenderer>().material = moduleMaterials[3];
                        break;
                    default:
                        correctIndicatorObjects[j].SetActive(false);
                        break;
                }
            }
            yield return new WaitForSeconds(0.05f);
        }
        for (int i = 0; i < 3; i++)
        {
            correctIndicatorObjects[i].SetActive(false);
            correctIndicatorObjects[i].GetComponent<MeshRenderer>().material = localModuleMaterials[0];
            StartCoroutine(ShowHideIndicator(false, i, false));
        }
        StopCoroutine(flickerCoroutine);
        if (!isWhite)
        {
            isWhite = true;
            StartCoroutine(SwitchColor());
        }
        float t = 0f;
        Vector3 oldScale = new Vector3(voidLightObject.transform.localScale.x, voidLightObject.transform.localScale.y, voidLightObject.transform.localScale.z);
        Vector3 newScale = new Vector3(0.01f, 0.01f, voidLightObject.transform.localScale.z);
        while (t < 1f)
        {
            yield return null;
            t += Time.deltaTime * 0.65f;
            voidLightObject.transform.localScale = Vector3.Lerp(oldScale, newScale, t);
        }
        module.HandleStrike();
        Debug.LogFormat("[Nullshapes #{0}] At least 1 of the submitted states was incorrect, strike! Regenerating arrows for next submission...", moduleId);
        gridMovements = new List<List<int>>();
        GenerateMovesAndGetCorrectStates();
        for (int i = 0; i < 3; i++)
            correctIndicatorObjects[i].SetActive(true);
        willStrike = false;
        animating = false;
        flickerCoroutine = StartCoroutine(FlickerVoidLight());
    }

    IEnumerator ShowHideArrows(int stateIndex)
    {
        List<GameObject> generatedArrows = new List<GameObject>();
        for (int i = 0; i < gridMovements[stateIndex].Count; i++)
        {
            GameObject arrow;
            switch (gridMovements[stateIndex].Count)
            {
                case 3:
                    arrow = Instantiate(arrowObject, arrow3Transforms[i]);
                    arrow.transform.localEulerAngles = new Vector3(arrow.transform.localEulerAngles.x, arrow.transform.localEulerAngles.y + (gridMovements[stateIndex][i] * 90), arrow.transform.localEulerAngles.z);
                    arrow.SetActive(true);
                    generatedArrows.Add(arrow);
                    break;
                case 4:
                    arrow = Instantiate(arrowObject, arrow4Transforms[i]);
                    arrow.transform.localEulerAngles = new Vector3(arrow.transform.localEulerAngles.x, arrow.transform.localEulerAngles.y + (gridMovements[stateIndex][i] * 90), arrow.transform.localEulerAngles.z);
                    arrow.SetActive(true);
                    generatedArrows.Add(arrow);
                    break;
                default:
                    arrow = Instantiate(arrowObject, arrow5Transforms[i]);
                    arrow.transform.localEulerAngles = new Vector3(arrow.transform.localEulerAngles.x, arrow.transform.localEulerAngles.y + (gridMovements[stateIndex][i] * 90), arrow.transform.localEulerAngles.z);
                    arrow.SetActive(true);
                    generatedArrows.Add(arrow);
                    break;
            }
        }
        for (int i = 0; i < generatedArrows.Count; i++)
            StartCoroutine(ShowHideArrow(generatedArrows[i], true));
        yield return new WaitForSeconds(7f);
        for (int i = 0; i < generatedArrows.Count; i++)
            StartCoroutine(ShowHideArrow(generatedArrows[i], false));
        yield return new WaitForSeconds(0.5f);
        for (int i = 0; i < generatedArrows.Count; i++)
            Destroy(generatedArrows[i]);
        showingArrows = false;
    }

    IEnumerator ShowHideArrow(GameObject arrow, bool showArrow)
    {
        float t = 0f;
        Vector3 oldPosition = new Vector3(arrow.transform.localPosition.x, arrow.transform.localPosition.y, arrow.transform.localPosition.z);
        Vector3 newPosition = showArrow ? new Vector3(arrow.transform.localPosition.x, arrow.transform.localPosition.y + 0.0025f, arrow.transform.localPosition.z) : new Vector3(arrow.transform.localPosition.x, arrow.transform.localPosition.y - 0.0025f, arrow.transform.localPosition.z);
        while (t < 1f)
        {
            yield return null;
            t += Time.deltaTime * 3.5f;
            arrow.transform.localPosition = Vector3.Lerp(oldPosition, newPosition, t);
        }
    }

    IEnumerator ShowHideIndicator(bool isStateIndicator, int indicatorIndex, bool showIndicator)
    {
        GameObject[] indicators = isStateIndicator ? stateIndicatorObjects : correctIndicatorObjects;
        float t = 0f;
        Vector3 oldPosition = new Vector3(indicators[indicatorIndex].transform.localPosition.x, indicators[indicatorIndex].transform.localPosition.y, indicators[indicatorIndex].transform.localPosition.z);
        Vector3 newPosition = showIndicator ? new Vector3(indicators[indicatorIndex].transform.localPosition.x, indicators[indicatorIndex].transform.localPosition.y + 0.006f, indicators[indicatorIndex].transform.localPosition.z) : new Vector3(indicators[indicatorIndex].transform.localPosition.x, indicators[indicatorIndex].transform.localPosition.y - 0.006f, indicators[indicatorIndex].transform.localPosition.z);
        while (t < 1f)
        {
            yield return null;
            t += Time.deltaTime * 3.5f;
            indicators[indicatorIndex].transform.localPosition = Vector3.Lerp(oldPosition, newPosition, t);
        }
    }

    IEnumerator RotateCorrectIndicators()
    {
        while (!moduleSolved)
        {
            yield return null;
            correctIndicatorObjectsTransform.localEulerAngles = new Vector3(correctIndicatorObjectsTransform.transform.localEulerAngles.x, correctIndicatorObjectsTransform.transform.localEulerAngles.y + (correctIndicatorRotationAmount * Time.deltaTime), correctIndicatorObjectsTransform.transform.localEulerAngles.z);
        }
    }

    IEnumerator SwitchColor()
    {
        float t = 0f;
        while (t < 1f)
        {
            yield return null;
            t += Time.deltaTime;
            if (isWhite)
            {
                localModuleMaterials[0].SetFloat("_Blend", 1 - t);
                localModuleMaterials[1].SetFloat("_Blend", t);
            }
            else
            {
                localModuleMaterials[0].SetFloat("_Blend", t);
                localModuleMaterials[1].SetFloat("_Blend", 1 - t);
            }
        }
        if (isWhite)
        {
            localModuleMaterials[0].SetFloat("_Blend", 0);
            localModuleMaterials[1].SetFloat("_Blend", 1);
        }
        else
        {
            localModuleMaterials[0].SetFloat("_Blend", 1);
            localModuleMaterials[1].SetFloat("_Blend", 0);
        }
        if (submitting)
            animating = false;
    }

    IEnumerator FlickerVoidLight()
    {
        while (!moduleSolved)
        {
            float t = 0f;
            float randomOffset = Random.Range(0.001f, 0.003f);
            float randomSpeed = Random.Range(5f, 8f);
            Vector3 oldScale = new Vector3(voidLightObject.transform.localScale.x, voidLightObject.transform.localScale.y, voidLightObject.transform.localScale.z);
            Vector3 newScale = new Vector3(voidLightObject.transform.localScale.x + randomOffset, voidLightObject.transform.localScale.y + randomOffset, voidLightObject.transform.localScale.z);
            while (t < 1f)
            {
                yield return null;
                t += Time.deltaTime * randomSpeed;
                voidLightObject.transform.localScale = Vector3.Lerp(oldScale, newScale, t);
            }
            t = 0f;
            while (t < 1f)
            {
                yield return null;
                t += Time.deltaTime * randomSpeed;
                voidLightObject.transform.localScale = Vector3.Lerp(newScale, oldScale, t);
            }
        }
    }

    IEnumerator SpawnVoidLightParticles()
    {
        int countdownToShape = Random.Range(20, 41);
        bool leftShape = false;
        while (!moduleSolved)
        {
            countdownToShape--;
            if (countdownToShape <= 0)
            {
                countdownToShape = Random.Range(20, 41);
                leftShape = !leftShape;
                float chosenStartingRotation = Random.Range(0f, 360f);
                if (leftShape)
                {
                    switch (displayedShapes[0])
                    {
                        case 0: // Square
                            for (int i = 0; i < 4; i++)
                                StartCoroutine(SpawnVoidLightParticle(chosenStartingRotation + (i * 90)));
                            break;
                        case 1: // Equilateral Triangle
                            for (int i = 0; i < 3; i++)
                                StartCoroutine(SpawnVoidLightParticle(chosenStartingRotation + (i * 120)));
                            break;
                        case 2: // Rectangle
                            int[] rectangleOffsets = { 0, 50, 180, 230 };
                            for (int i = 0; i < 4; i++)
                                StartCoroutine(SpawnVoidLightParticle(chosenStartingRotation + rectangleOffsets[i]));
                            break;
                        default: // Heart
                            for (int i = 0; i < 2; i++)
                                StartCoroutine(SpawnVoidLightParticle(chosenStartingRotation + (i * 180)));
                            break;
                    }
                }
                else
                {
                    switch (displayedShapes[1])
                    {
                        case 0: // Right Triangle
                            for (int i = 0; i < 3; i++)
                                StartCoroutine(SpawnVoidLightParticle(chosenStartingRotation + (i * 90)));
                            break;
                        case 1: // Pentagon
                            for (int i = 0; i < 5; i++)
                                StartCoroutine(SpawnVoidLightParticle(chosenStartingRotation + (i * 72)));
                            break;
                        case 2: // Trapezoid
                            int[] trapezoidOffsets = { 0, 60, 200, 260 };
                            for (int i = 0; i < 4; i++)
                                StartCoroutine(SpawnVoidLightParticle(chosenStartingRotation + trapezoidOffsets[i]));
                            break;
                        default: // Crescent
                            for (int i = 0; i < 2; i++)
                                StartCoroutine(SpawnVoidLightParticle(chosenStartingRotation + (i * 120)));
                            break;
                    }
                }
            }
            else
            {
                int numberToSpawn = Random.Range(1, 5);
                for (int i = 0; i < numberToSpawn; i++)
                    StartCoroutine(SpawnVoidLightParticle());
            }
            yield return new WaitForSeconds(Random.Range(0.2f, 0.5f));
        }
    }

    IEnumerator SpawnVoidLightParticle(float baseRotation = -1f)
    {
        GameObject particle = Instantiate(particleObject, moduleObjectTransform);
        particle.SetActive(true);
        particle.transform.localEulerAngles = new Vector3(particle.transform.localEulerAngles.x, baseRotation > 0f ? baseRotation : Random.Range(0f, 360f), particle.transform.localEulerAngles.z);
        Transform particleTransform = particle.transform.GetChild(0);
        while (particleTransform.localPosition.z < 0.09f)
        {
            yield return null;
            particle.transform.localEulerAngles = new Vector3(particle.transform.localEulerAngles.x, particle.transform.localEulerAngles.y + (45f * Time.deltaTime), particle.transform.localEulerAngles.z);
            particleTransform.localPosition = new Vector3(particleTransform.localPosition.x, particleTransform.localPosition.y, particleTransform.localPosition.z + (0.018f * Time.deltaTime));
        }
        Destroy(particle);
    }
}