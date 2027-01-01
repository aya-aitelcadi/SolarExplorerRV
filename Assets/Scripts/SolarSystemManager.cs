using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

// Chef d'orchestre : fiches d'info, boutons, orbites, comparaison de planètes, panneaux.
public class SolarSystemManager : MonoBehaviour
{
    public static SolarSystemManager Instance;

    public TravelManager travel;
    public Transform playerCamera;      // la Main Camera (dans XR Origin)
    public GameObject infoPanel;        // l'objet InfoCanvas
    public GameObject assistantPanel;   // l'objet AssistantCanvas
    public AssistantController assistant;
    public TMP_Text titleText;
    public TMP_Text bodyText;
    public PlanetMotion[] planets;      // les 8 planètes (pour les orbites)

    PlanetInfo selected, previous;
    bool orbitsVisible = true;
    readonly List<GameObject> clones = new List<GameObject>();
    List<PlanetInfo> all;

    public PlanetInfo SelectedPlanet { get { return selected; } }

    public List<PlanetInfo> AllPlanets
    {
        get
        {
            if (all == null)
            {
                all = new List<PlanetInfo>();
                foreach (PlanetMotion m in planets)
                {
                    PlanetInfo i = m != null ? m.GetComponent<PlanetInfo>() : null;
                    if (i != null) all.Add(i);
                }
            }
            return all;
        }
    }

    void Awake() { Instance = this; }

    IEnumerator Start()
    {
        yield return null;   // on laisse le temps de placer le joueur
        if (playerCamera == null && Camera.main != null) playerCamera = Camera.main.transform;
        titleText.text = "Solar Explorer VR";
        bodyText.text = "Pointe une planète avec la manette et appuie sur la gâchette.\n\n"
            + "Pour comparer : choisis une planète, puis une deuxième, puis appuie sur Comparer.";
        PlacePanels();
    }

    // ----- Sélection d'une planète -----
    public void SelectPlanet(PlanetInfo p) { SelectPlanet(p, true); }

    public void SelectPlanet(PlanetInfo p, bool notifyAssistant)
    {
        if (p != selected) { previous = selected; selected = p; }
        titleText.text = p.planetName;
        string hint = previous != null && previous != selected
            ? "\n\nComparer : " + selected.planetName + " et " + previous.planetName + " (bouton Comparer)."
            : "\n\nChoisis une 2e planète pour comparer.";
        bodyText.text = "Diamètre : " + p.diameterKm.ToString("N0") + " km\nDistance au Soleil : "
            + p.distanceMillionKm.ToString("N0") + " millions de km\nRévolution : "
            + p.revolution + "\n\n" + p.fact + hint;
        PlacePanels();
        if (notifyAssistant && assistant != null) assistant.OnPlanetSelected(p);
    }

    public PlanetInfo FindPlanet(string name)
    {
        string n = Norm(name);
        foreach (PlanetInfo p in AllPlanets)
            if (Norm(p.planetName) == n) return p;
        return null;
    }

    // Choisit une planète et y voyage (utilisé par la voix : "emmène-moi sur Mars").
    public void VisitPlanet(PlanetInfo p)
    {
        SelectPlanet(p, false);
        VisitSelected();
    }

    // ----- Boutons -----
    public void VisitSelected()
    {
        if (selected != null) Travel(selected.viewPoint);
    }

    public void GoToOverview() { Travel(travel.overviewPoint); }

    public void ToggleOrbits()
    {
        orbitsVisible = !orbitsVisible;
        foreach (PlanetMotion m in planets) m.SetOrbitVisible(orbitsVisible);
    }

    public void ToggleCompare()
    {
        if (clones.Count > 0)
        {
            CloseComparison();
            if (selected != null) SelectPlanet(selected, false);
            return;
        }
        if (selected == null || previous == null)
        {
            bodyText.text = "Sélectionne deux planètes différentes, puis appuie sur Comparer.";
            return;
        }
        float sA = selected.diameterKm / 12742f;   // Terre = 1
        float sB = previous.diameterKm / 12742f;
        Vector3 mid = playerCamera.position + playerCamera.forward * 40f;
        Vector3 right = playerCamera.right;
        Spawn(previous, mid - right * (sB + 1f), sB);
        Spawn(selected, mid + right * (sA + 1f), sA);
        titleText.text = "Comparaison";
        bodyText.text = CompareText(selected, previous);
        if (assistant != null) assistant.OnCompare(selected, previous);
    }

    // ----- Fonctions internes -----
    string CompareText(PlanetInfo a, PlanetInfo b)
    {
        PlanetInfo big = a.diameterKm >= b.diameterKm ? a : b;
        PlanetInfo small = big == a ? b : a;
        float ratio = big.diameterKm / small.diameterKm;
        return big.planetName + " est " + ratio.ToString("0.0") + " fois plus large que " + small.planetName
            + " (" + big.diameterKm.ToString("N0") + " km contre " + small.diameterKm.ToString("N0") + " km).\n"
            + "Distance au Soleil : " + a.planetName + " " + a.distanceMillionKm.ToString("N0") + " M km, "
            + b.planetName + " " + b.distanceMillionKm.ToString("N0") + " M km.\n"
            + "Une année : " + a.planetName + " " + a.revolution + ", " + b.planetName + " " + b.revolution + ".";
    }

    void Spawn(PlanetInfo p, Vector3 pos, float scale)
    {
        GameObject c = Instantiate(p.model.gameObject, pos, Quaternion.identity);
        c.transform.localScale = Vector3.one * scale;
        Destroy(c.GetComponent<Collider>());
        clones.Add(c);
    }

    void CloseComparison()
    {
        foreach (GameObject c in clones) Destroy(c);
        clones.Clear();
    }

    void Travel(Transform target)
    {
        CloseComparison();
        infoPanel.SetActive(false);
        if (assistantPanel != null) assistantPanel.SetActive(false);
        travel.GoTo(target);
        StartCoroutine(ShowPanelsAfterTravel());
    }

    IEnumerator ShowPanelsAfterTravel()
    {
        yield return new WaitForSeconds(travel.duration + 0.2f);
        PlacePanels();
        infoPanel.SetActive(true);
        if (assistantPanel != null) assistantPanel.SetActive(true);
    }

    // Place le panneau d'infos à 2 m devant le joueur et l'assistant à sa droite, tournés vers lui.
    void PlacePanels()
    {
        if (playerCamera == null) return;
        Vector3 pos = playerCamera.position + playerCamera.forward * 2f;
        infoPanel.transform.position = pos;
        infoPanel.transform.rotation = Quaternion.LookRotation(pos - playerCamera.position);

        if (assistantPanel != null)
        {
            Vector3 flat = Vector3.ProjectOnPlane(playerCamera.forward, Vector3.up);
            if (flat.sqrMagnitude < 0.001f) flat = Vector3.forward;
            Vector3 dir = Quaternion.AngleAxis(42f, Vector3.up) * flat.normalized;
            Vector3 pos2 = playerCamera.position + dir * 2.2f;
            pos2.y = pos.y;
            assistantPanel.transform.position = pos2;
            assistantPanel.transform.rotation = Quaternion.LookRotation(pos2 - playerCamera.position);
        }
    }

    static string Norm(string s)
    {
        return s.ToLowerInvariant().Replace("é", "e").Replace("è", "e").Replace("ê", "e");
    }
}
