using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class PuzzleBuilder : EditorWindow
{
    private static readonly string[] NpcNames =
    {
        "Story Teller", "Trader (Yellow)", "Traitor", "Easter Elf", "Key Seller",
        "Elf Girl", "Tunnel Guard", "Snow Elf", "Trader (Orange)", "Santa"
    };

    private GameObject elfModel;
    private GameObject santaModel;
    private Material originalElfMaterial;
    private Material[] npcMaterials = new Material[NpcNames.Length];
    private Vector2 scroll;

    private Transform root;
    private int roomIndex;

    [MenuItem("Tools/Puzzle Builder")]
    private static void OpenWindow() => GetWindow<PuzzleBuilder>("Puzzle Builder");

    private void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);

        EditorGUILayout.HelpBox(
            "Drag your Quest Giver from the Hierarchy into Elf Model so every NPC is a copy of him (animation and collider included). " +
            "Leave it empty to get grey capsules instead.\n\n" +
            "Everything is created around the Scene view camera inside one object called PUZZLE. Drag each room group into its room afterwards.",
            MessageType.Info);

        elfModel = (GameObject)EditorGUILayout.ObjectField("Elf Model", elfModel, typeof(GameObject), true);
        santaModel = (GameObject)EditorGUILayout.ObjectField("Santa Model (optional)", santaModel, typeof(GameObject), true);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Elf Colours (optional)", EditorStyles.boldLabel);
        originalElfMaterial = (Material)EditorGUILayout.ObjectField("Material To Replace", originalElfMaterial, typeof(Material), false);
        for (int i = 0; i < NpcNames.Length; i++)
            npcMaterials[i] = (Material)EditorGUILayout.ObjectField(NpcNames[i], npcMaterials[i], typeof(Material), false);

        EditorGUILayout.Space();
        if (GUILayout.Button("Build Puzzle", GUILayout.Height(40))) Build();

        EditorGUILayout.EndScrollView();
    }

    private void Build()
    {
        if (GameObject.Find("PUZZLE") != null &&
            !EditorUtility.DisplayDialog("Puzzle Builder", "A PUZZLE object already exists. Build another one anyway?", "Build", "Cancel"))
            return;

        Vector3 origin = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
        GameObject rootGo = new GameObject("PUZZLE");
        rootGo.transform.position = origin;
        root = rootGo.transform;
        roomIndex = 0;

        Color grey = new Color(0.45f, 0.45f, 0.48f);
        Color blue = new Color(0.2f, 0.35f, 0.9f);
        Color green = new Color(0.15f, 0.65f, 0.3f);
        Color gold = new Color(1f, 0.78f, 0.15f);
        Color red = new Color(0.85f, 0.1f, 0.15f);
        Color brown = new Color(0.45f, 0.28f, 0.15f);
        Color white = new Color(0.9f, 0.95f, 1f);

        Transform firstRoom = Room("1st Room");
        Door door5 = MakeDoor(firstRoom, "Door 5 - to Key Seller", "Key Seller Door", false, "Locked. It must open from the other side.", green, new Vector3(2f, 1.1f, 0f));
        MakeDoor(firstRoom, "Staff Only Door", "Staff Pass", false, "Staff only.", grey, new Vector3(2f, 1.1f, 2f));

        Transform cabin = Room("Cabin");
        MakeItem(cabin, "Firewood", brown, new Vector3(-1.5f, 0.5f, 0f), false);
        GameObject cabinKey = MakeItem(cabin, "Cabin Key", grey, new Vector3(-1.5f, 0.5f, 1f), true);
        MakeDoor(cabin, "Door 2 - to Trader", "Cabin Key", true, "Locked. I need a key.", grey, new Vector3(2f, 1.1f, 0f));
        NPCDialogue storyTeller = MakeNpc(cabin, 0, "Story Teller",
            new[] { "Ah, a visitor. Sit by the fire.", "The Trader next door is always freezing. He'd trade anything for something to burn.", "Take the key on the mantel. It opens his door." },
            "", null, null);
        Show(Evt(storyTeller, "onDialogueFinished"), cabinKey);

        Transform traderYellow = Room("Trader Yellow Room");
        GameObject blueKey = MakeItem(traderYellow, "Blue Key", blue, new Vector3(-1.5f, 0.5f, 0f), true);
        MakeDoor(traderYellow, "Door 3 - to Traitor", "Blue Key", true, "It's locked. The lock is painted blue.", blue, new Vector3(2f, 1.1f, 0f));
        NPCDialogue traderY = MakeNpc(traderYellow, 1, "Trader",
            new[] { "Thanks again for the firewood!" },
            "Firewood",
            new[] { "Brrr... it's freezing in here.", "Bring me something to burn and I'll make it worth your while." },
            new[] { "Firewood! Finally!", "Here, take this blue key. It opens the door to the east." });
        Show(Evt(traderY, "onItemGiven"), blueKey);

        Transform traitorRoom = Room("Traitor Room");
        Door door4 = MakeDoor(traitorRoom, "Door 4 - to Easter Egg", "Traitor Door", false, "Locked. Maybe the elf in here can open it.", grey, new Vector3(2f, 1.1f, 0f));
        NPCDialogue traitor = MakeNpc(traitorRoom, 2, "Traitor",
            new[] { "Santa? He went home. There's nothing to find here.", "...Fine. Look in the back room if you must. I unlocked it." },
            "", null, null);
        OpenDoor(Evt(traitor, "onDialogueFinished"), door4);

        Transform easterRoom = Room("Easter Egg Room");
        MakeItem(easterRoom, "Golden Egg", gold, new Vector3(-1.5f, 0.5f, 0f), false);
        MakeNpc(easterRoom, 3, "Easter Elf",
            new[] { "Shh! Nobody knows about this room.", "Take the golden egg. The Key Seller loves shiny things." },
            "", null, null);

        Transform keySellerRoom = Room("Key Seller Room");
        GameObject greenKey = MakeItem(keySellerRoom, "Green Key", green, new Vector3(-1.5f, 0.5f, 0f), true);
        MakeDoor(keySellerRoom, "Door 6 - to Elf Girl and Tunnel", "Green Key", true, "Locked. The lock is painted green.", green, new Vector3(2f, 1.1f, 0f));
        NPCDialogue keySeller = MakeNpc(keySellerRoom, 4, "Key Seller",
            new[] { "Pleasure doing business." },
            "Golden Egg",
            new[] { "Keys cost something shiny, friend." },
            new[] { "A golden egg! Here's the green key. It opens the north door.", "I've also unlocked the door back to the first room." });
        UnityEvent keySellerGiven = Evt(keySeller, "onItemGiven");
        Show(keySellerGiven, greenKey);
        OpenDoor(keySellerGiven, door5);

        Transform elfGirlRoom = Room("Elf Girl Room");
        GameObject tunnelPass = MakeItem(elfGirlRoom, "Tunnel Pass", white, new Vector3(-1.5f, 0.5f, 0f), true);
        NPCDialogue elfGirl = MakeNpc(elfGirlRoom, 5, "Elf Girl",
            new[] { "You're going to save Santa?", "The tunnel guard is my brother. Show him the pass on my nightstand." },
            "", null, null);
        Show(Evt(elfGirl, "onDialogueFinished"), tunnelPass);

        Transform tunnelRoom = Room("Tunnel Guard Room");
        Door door7 = MakeDoor(tunnelRoom, "Door 7 - to Snow Elf", "Guard Door", false, "Locked. The guard has the key.", brown, new Vector3(2f, 1.1f, 0f));
        Door door8 = MakeDoor(tunnelRoom, "Door 8 - to Trader Orange", "Guard Door", false, "Locked. The guard has the key.", brown, new Vector3(2f, 1.1f, 1.5f));
        MakeDoor(tunnelRoom, "Door 9 - to Santa", "Santa Key", true, "A heavy red door. It needs a special key.", red, new Vector3(2f, 1.1f, 3f));
        NPCDialogue guard = MakeNpc(tunnelRoom, 6, "Tunnel Guard",
            new[] { "Go on, the doors are open." },
            "Tunnel Pass",
            new[] { "Nobody passes without a pass." },
            new[] { "My sister sent you? Fine.", "The Snow Elf and the Trader will help you. Doors are open." });
        UnityEvent guardGiven = Evt(guard, "onItemGiven");
        OpenDoor(guardGiven, door7);
        OpenDoor(guardGiven, door8);

        Transform snowRoom = Room("Snow Elf Room");
        GameObject snowGlobe = MakeItem(snowRoom, "Snow Globe", white, new Vector3(-1.5f, 0.5f, 0f), true);
        NPCDialogue snowElf = MakeNpc(snowRoom, 7, "Snow Elf",
            new[] { "Take this snow globe.", "The Trader in the tent has wanted one for years." },
            "", null, null);
        Show(Evt(snowElf, "onDialogueFinished"), snowGlobe);

        Transform traderOrange = Room("Trader Orange Room");
        GameObject santaKey = MakeItem(traderOrange, "Santa Key", red, new Vector3(-1.5f, 0.5f, 0f), true);
        NPCDialogue traderO = MakeNpc(traderOrange, 8, "Trader",
            new[] { "Go save him!" },
            "Snow Globe",
            new[] { "I only trade for something magical." },
            new[] { "A real snow globe!", "Here, the key to Santa's cell." });
        Show(Evt(traderO, "onItemGiven"), santaKey);

        Transform santaRoom = Room("Santa Room");
        NPCDialogue santa = MakeNpc(santaRoom, 9, "A Pácbanlévő Télapó",
            new[] { "You found me!", "The Traitor locked me in here. Thank you, friend. Merry Christmas!" },
            "", null, null);
        Show(Evt(santa, "onDialogueFinished"), MakeEndScreen());

        Undo.RegisterCreatedObjectUndo(rootGo, "Build Puzzle");
        Selection.activeGameObject = rootGo;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(rootGo.scene);
        Debug.Log("Puzzle Builder: done. Drag each group under PUZZLE into its room, then save the scene.");
    }

    private Transform Room(string name)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(root, false);
        g.transform.localPosition = new Vector3((roomIndex % 4) * 7f, 0f, (roomIndex / 4) * 7f);
        roomIndex++;
        return g.transform;
    }

    private Door MakeDoor(Transform parent, string name, string item, bool consume, string lockedMessage, Color color, Vector3 pos)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(1.2f, 2.2f, 0.15f);
        go.GetComponent<Renderer>().sharedMaterial = Mat(color);

        Door door = go.AddComponent<Door>();
        SerializedObject so = new SerializedObject(door);
        so.FindProperty("requiredItem").stringValue = item;
        so.FindProperty("consumeItem").boolValue = consume;
        so.FindProperty("lockedMessage").stringValue = lockedMessage;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (door.onOpened == null) door.onOpened = new UnityEvent();
        UnityEventTools.AddBoolPersistentListener(door.onOpened, go.SetActive, false);
        EditorUtility.SetDirty(door);
        return door;
    }

    private GameObject MakeItem(Transform parent, string itemName, Color color, Vector3 pos, bool hidden)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = itemName;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * 0.25f;
        go.GetComponent<Renderer>().sharedMaterial = Mat(color);
        go.GetComponent<Collider>().isTrigger = true;

        ItemPickup pickup = go.AddComponent<ItemPickup>();
        SerializedObject so = new SerializedObject(pickup);
        so.FindProperty("itemName").stringValue = itemName;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (hidden) go.SetActive(false);
        return go;
    }

    private NPCDialogue MakeNpc(Transform parent, int index, string characterName, string[] lines, string wants, string[] without, string[] given)
    {
        GameObject source = index == 9 && santaModel != null ? santaModel : elfModel;
        GameObject go;
        Vector3 pos = new Vector3(0f, 0f, 0f);

        if (source != null)
        {
            go = PrefabUtility.IsPartOfPrefabAsset(source)
                ? (GameObject)PrefabUtility.InstantiatePrefab(source)
                : Instantiate(source);
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            pos.y = 1f;
        }

        go.name = NpcNames[index];
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.SetActive(true);

        if (go.GetComponentInChildren<Collider>() == null)
        {
            CapsuleCollider c = go.AddComponent<CapsuleCollider>();
            c.center = new Vector3(0f, 1f, 0f);
            c.height = 2f;
            c.radius = 0.4f;
        }

        Material newMat = npcMaterials[index];
        if (newMat != null)
        {
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (originalElfMaterial == null || mats[i] == originalElfMaterial) mats[i] = newMat;
                r.sharedMaterials = mats;
            }
        }

        NPCDialogue npc = go.GetComponent<NPCDialogue>();
        if (npc == null) npc = go.AddComponent<NPCDialogue>();

        SerializedObject so = new SerializedObject(npc);
        so.FindProperty("characterName").stringValue = characterName;
        so.FindProperty("onlyOnce").boolValue = false;
        SetLines(so.FindProperty("lines"), lines);
        so.FindProperty("requiredItem").stringValue = wants ?? "";
        so.FindProperty("takeItem").boolValue = true;
        if (without != null) SetLines(so.FindProperty("linesWithoutItem"), without);
        if (given != null) SetLines(so.FindProperty("linesWhenGiven"), given);
        so.ApplyModifiedPropertiesWithoutUndo();

        Clear(Evt(npc, "onDialogueStarted"));
        Clear(Evt(npc, "onDialogueFinished"));
        Clear(Evt(npc, "onItemGiven"));
        EditorUtility.SetDirty(npc);
        return npc;
    }

    private static void SetLines(SerializedProperty prop, string[] lines)
    {
        prop.arraySize = lines.Length;
        for (int i = 0; i < lines.Length; i++) prop.GetArrayElementAtIndex(i).stringValue = lines[i];
    }

    private GameObject MakeEndScreen()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            GameObject cg = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = cg.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Undo.RegisterCreatedObjectUndo(cg, "Build Puzzle");
        }

        GameObject panel = new GameObject("The End", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        Stretch(panel.GetComponent<RectTransform>());
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.9f);

        GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGo.transform.SetParent(panel.transform, false);
        Stretch(textGo.GetComponent<RectTransform>());
        TextMeshProUGUI tmp = textGo.GetComponent<TextMeshProUGUI>();
        tmp.text = "THE END\n<size=50%>You saved Santa!</size>";
        tmp.fontSize = 96;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;

        panel.transform.SetAsLastSibling();
        panel.SetActive(false);
        Undo.RegisterCreatedObjectUndo(panel, "Build Puzzle");
        return panel;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static UnityEvent Evt(Object target, string fieldName)
    {
        FieldInfo f = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        UnityEvent e = f.GetValue(target) as UnityEvent;
        if (e == null)
        {
            e = new UnityEvent();
            f.SetValue(target, e);
        }
        return e;
    }

    private static void Clear(UnityEvent e)
    {
        for (int i = e.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(e, i);
    }

    private static void Show(UnityEvent e, GameObject go)
    {
        UnityEventTools.AddBoolPersistentListener(e, go.SetActive, true);
    }

    private static void OpenDoor(UnityEvent e, Door door)
    {
        UnityEventTools.AddVoidPersistentListener(e, door.Open);
    }

    private static Material Mat(Color color)
    {
        const string folder = "Assets/PuzzleBuilder";
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets", "PuzzleBuilder");

        string path = $"{folder}/Puzzle_{ColorUtility.ToHtmlStringRGB(color)}.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        m = new Material(shader);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        else if (m.HasProperty("_Color")) m.SetColor("_Color", color);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
