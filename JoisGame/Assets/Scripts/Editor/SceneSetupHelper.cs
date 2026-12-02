#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Jois.UI;
using Jois.Level;

namespace Jois.Editor
{
    public static class SceneSetupHelper
    {
        [MenuItem("Tools/Jois/1. Создать или обновить Canvas (UI Урока + HUD)", false, 1)]
        [MenuItem("Window/Jois/1. Создать или обновить Canvas (UI Урока + HUD)", false, 1)]
        public static void CreateLessonUI()
        {
            // 1. Ensure ProgressionManager in scene
            var progManager = Object.FindAnyObjectByType<ProgressionManager>();
            if (progManager == null)
            {
                var mgrObj = new GameObject("ProgressionManager");
                progManager = mgrObj.AddComponent<ProgressionManager>();
                Undo.RegisterCreatedObjectUndo(mgrObj, "Create ProgressionManager");
            }

            // 2. Find or create Canvas
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            GameObject canvasObj;

            if (canvas == null)
            {
                canvasObj = new GameObject("LessonCanvas");
                canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                canvasObj.AddComponent<GraphicRaycaster>();
                Undo.RegisterCreatedObjectUndo(canvasObj, "Create Canvas");
            }
            else
            {
                canvasObj = canvas.gameObject;
            }

            // 3. Ensure EventSystem with Input System UI module
            var eventSystem = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
            if (eventSystem == null)
            {
                var eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
#if ENABLE_INPUT_SYSTEM
                eventSystemObj.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif
                Undo.RegisterCreatedObjectUndo(eventSystemObj, "Create EventSystem");
            }

            // 4. Add or get LessonUI component
            var lessonUI = canvasObj.GetComponent<LessonUI>();
            if (lessonUI == null)
            {
                lessonUI = canvasObj.AddComponent<LessonUI>();
            }

            // 5. Prompt Panel (Bottom-center hint)
            Transform existingPrompt = canvasObj.transform.Find("PromptPanel");
            if (existingPrompt != null) Object.DestroyImmediate(existingPrompt.gameObject);

            GameObject promptObj = new GameObject("PromptPanel");
            promptObj.transform.SetParent(canvasObj.transform, false);
            var promptRect = promptObj.AddComponent<RectTransform>();
            promptRect.anchorMin = new Vector2(0.5f, 0.12f);
            promptRect.anchorMax = new Vector2(0.5f, 0.12f);
            promptRect.pivot = new Vector2(0.5f, 0.5f);
            promptRect.sizeDelta = new Vector2(680, 60);

            var promptBg = promptObj.AddComponent<Image>();
            promptBg.color = new Color(0.08f, 0.1f, 0.15f, 0.9f);

            GameObject promptTextObj = new GameObject("Text");
            promptTextObj.transform.SetParent(promptObj.transform, false);
            var promptTextRect = promptTextObj.AddComponent<RectTransform>();
            promptTextRect.anchorMin = Vector2.zero;
            promptTextRect.anchorMax = Vector2.one;
            promptTextRect.sizeDelta = Vector2.zero;
            var promptTmp = promptTextObj.AddComponent<TextMeshProUGUI>();
            promptTmp.text = "Нажмите [E], чтобы открыть урок";
            promptTmp.fontSize = 24;
            promptTmp.alignment = TextAlignmentOptions.Center;
            promptTmp.color = Color.white;
            promptTmp.raycastTarget = false;

            // 6. HUD Panel (Top-left)
            Transform existingHUD = canvasObj.transform.Find("HUDPanel");
            if (existingHUD != null) Object.DestroyImmediate(existingHUD.gameObject);

            GameObject hudObj = new GameObject("HUDPanel");
            hudObj.transform.SetParent(canvasObj.transform, false);
            var hudRect = hudObj.AddComponent<RectTransform>();
            hudRect.anchorMin = new Vector2(0.02f, 0.91f);
            hudRect.anchorMax = new Vector2(0.28f, 0.97f);
            hudRect.pivot = new Vector2(0f, 1f);
            hudRect.sizeDelta = Vector2.zero;

            var hudBg = hudObj.AddComponent<Image>();
            hudBg.color = new Color(0.1f, 0.12f, 0.16f, 0.85f);

            GameObject hudTextObj = new GameObject("HUDText");
            hudTextObj.transform.SetParent(hudObj.transform, false);
            var hudTextRect = hudTextObj.AddComponent<RectTransform>();
            hudTextRect.anchorMin = Vector2.zero;
            hudTextRect.anchorMax = Vector2.one;
            hudTextRect.offsetMin = new Vector2(18, 0);
            hudTextRect.offsetMax = new Vector2(-18, 0);
            var hudTmp = hudTextObj.AddComponent<TextMeshProUGUI>();
            hudTmp.text = "Прогресс: 1 / 10 уровней";
            hudTmp.fontSize = 22;
            hudTmp.fontStyle = FontStyles.Bold;
            hudTmp.alignment = TextAlignmentOptions.MidlineLeft;
            hudTmp.color = new Color(0.4f, 0.85f, 1f, 1f);
            hudTmp.raycastTarget = false;

            // 7. Modal Window Panel (2-column layout)
            Transform existingWindow = canvasObj.transform.Find("LessonModalWindow");
            if (existingWindow != null) Object.DestroyImmediate(existingWindow.gameObject);

            GameObject windowObj = new GameObject("LessonModalWindow");
            windowObj.transform.SetParent(canvasObj.transform, false);
            var winRect = windowObj.AddComponent<RectTransform>();
            winRect.anchorMin = new Vector2(0.5f, 0.5f);
            winRect.anchorMax = new Vector2(0.5f, 0.5f);
            winRect.pivot = new Vector2(0.5f, 0.5f);
            winRect.sizeDelta = new Vector2(1280, 760);

            var winBg = windowObj.AddComponent<Image>();
            winBg.color = new Color(0.1f, 0.12f, 0.16f, 0.98f);

            // Title
            GameObject titleObj = new GameObject("TitleText");
            titleObj.transform.SetParent(windowObj.transform, false);
            var titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0.04f, 0.90f);
            titleRect.anchorMax = new Vector2(0.96f, 0.98f);
            titleRect.sizeDelta = Vector2.zero;
            var titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "Урок 1: Введение в C++";
            titleTmp.fontSize = 34;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.MidlineLeft;
            titleTmp.color = new Color(0.35f, 0.78f, 1f, 1f);

            // Left Column (Theory Card)
            GameObject theoryCard = new GameObject("TheoryCard");
            theoryCard.transform.SetParent(windowObj.transform, false);
            var theoryCardRect = theoryCard.AddComponent<RectTransform>();
            theoryCardRect.anchorMin = new Vector2(0.04f, 0.14f);
            theoryCardRect.anchorMax = new Vector2(0.48f, 0.88f);
            theoryCardRect.sizeDelta = Vector2.zero;

            var theoryCardBg = theoryCard.AddComponent<Image>();
            theoryCardBg.color = new Color(0.14f, 0.16f, 0.22f, 0.8f);

            GameObject theoryTextObj = new GameObject("TheoryText");
            theoryTextObj.transform.SetParent(theoryCard.transform, false);
            var theoryTextRect = theoryTextObj.AddComponent<RectTransform>();
            theoryTextRect.anchorMin = Vector2.zero;
            theoryTextRect.anchorMax = Vector2.one;
            theoryTextRect.offsetMin = new Vector2(20, 20);
            theoryTextRect.offsetMax = new Vector2(-20, -20);
            var theoryTmp = theoryTextObj.AddComponent<TextMeshProUGUI>();
            theoryTmp.text = "Теоретический материал урока...";
            theoryTmp.fontSize = 22;
            theoryTmp.lineSpacing = 4f;
            theoryTmp.alignment = TextAlignmentOptions.TopLeft;
            theoryTmp.color = new Color(0.9f, 0.92f, 0.96f, 1f);

            // Right Column (Challenge Area)
            GameObject taskCard = new GameObject("TaskCard");
            taskCard.transform.SetParent(windowObj.transform, false);
            var taskCardRect = taskCard.AddComponent<RectTransform>();
            taskCardRect.anchorMin = new Vector2(0.51f, 0.27f);
            taskCardRect.anchorMax = new Vector2(0.96f, 0.88f);
            taskCardRect.sizeDelta = Vector2.zero;

            var taskCardBg = taskCard.AddComponent<Image>();
            taskCardBg.color = new Color(0.13f, 0.15f, 0.2f, 0.8f);

            // 7.1 Quiz Container
            GameObject quizCont = new GameObject("QuizContainer");
            quizCont.transform.SetParent(taskCard.transform, false);
            var quizRect = quizCont.AddComponent<RectTransform>();
            quizRect.anchorMin = Vector2.zero;
            quizRect.anchorMax = Vector2.one;
            quizRect.offsetMin = new Vector2(20, 18);
            quizRect.offsetMax = new Vector2(-20, -18);

            GameObject quizQObj = new GameObject("QuestionText");
            quizQObj.transform.SetParent(quizCont.transform, false);
            var quizQRect = quizQObj.AddComponent<RectTransform>();
            quizQRect.anchorMin = new Vector2(0f, 0.65f);
            quizQRect.anchorMax = new Vector2(1f, 1f);
            quizQRect.sizeDelta = Vector2.zero;
            var quizQTmp = quizQObj.AddComponent<TextMeshProUGUI>();
            quizQTmp.text = "Вопрос испытания?";
            quizQTmp.fontSize = 24;
            quizQTmp.fontStyle = FontStyles.Bold;
            quizQTmp.alignment = TextAlignmentOptions.TopLeft;
            quizQTmp.color = Color.white;

            GameObject quizOpts = new GameObject("OptionsParent");
            quizOpts.transform.SetParent(quizCont.transform, false);
            var quizOptsRect = quizOpts.AddComponent<RectTransform>();
            quizOptsRect.anchorMin = new Vector2(0f, 0f);
            quizOptsRect.anchorMax = new Vector2(1f, 0.62f);
            quizOptsRect.sizeDelta = Vector2.zero;
            var quizLayout = quizOpts.AddComponent<VerticalLayoutGroup>();
            quizLayout.spacing = 12;
            quizLayout.childControlHeight = true;
            quizLayout.childControlWidth = true;
            quizLayout.childForceExpandHeight = false;

            // 7.2 Bug Container
            GameObject bugCont = new GameObject("BugContainer");
            bugCont.transform.SetParent(taskCard.transform, false);
            var bugRect = bugCont.AddComponent<RectTransform>();
            bugRect.anchorMin = Vector2.zero;
            bugRect.anchorMax = Vector2.one;
            bugRect.offsetMin = new Vector2(20, 16);
            bugRect.offsetMax = new Vector2(-20, -16);

            GameObject bugTObj = new GameObject("BugTaskText");
            bugTObj.transform.SetParent(bugCont.transform, false);
            var bugTRect = bugTObj.AddComponent<RectTransform>();
            bugTRect.anchorMin = new Vector2(0f, 0.84f);
            bugTRect.anchorMax = new Vector2(1f, 1f);
            bugTRect.sizeDelta = Vector2.zero;
            var bugTTmp = bugTObj.AddComponent<TextMeshProUGUI>();
            bugTTmp.text = "Найдите строку с ошибкой в коде ниже:";
            bugTTmp.fontSize = 22;
            bugTTmp.fontStyle = FontStyles.Bold;
            bugTTmp.alignment = TextAlignmentOptions.TopLeft;
            bugTTmp.color = Color.white;

            GameObject bugLines = new GameObject("BugLinesParent");
            bugLines.transform.SetParent(bugCont.transform, false);
            var bugLinesRect = bugLines.AddComponent<RectTransform>();
            bugLinesRect.anchorMin = new Vector2(0f, 0f);
            bugLinesRect.anchorMax = new Vector2(1f, 0.82f);
            bugLinesRect.sizeDelta = Vector2.zero;
            var bugLayout = bugLines.AddComponent<VerticalLayoutGroup>();
            bugLayout.spacing = 3;
            bugLayout.childControlHeight = true;
            bugLayout.childControlWidth = true;
            bugLayout.childForceExpandHeight = false;

            // 7.3 Feedback Panel
            GameObject feedbackObj = new GameObject("FeedbackPanel");
            feedbackObj.transform.SetParent(windowObj.transform, false);
            var feedbackRect = feedbackObj.AddComponent<RectTransform>();
            feedbackRect.anchorMin = new Vector2(0.51f, 0.14f);
            feedbackRect.anchorMax = new Vector2(0.96f, 0.25f);
            feedbackRect.sizeDelta = Vector2.zero;

            var feedbackBg = feedbackObj.AddComponent<Image>();
            feedbackBg.color = new Color(0.12f, 0.45f, 0.2f, 0.95f);

            GameObject feedbackTextObj = new GameObject("FeedbackText");
            feedbackTextObj.transform.SetParent(feedbackObj.transform, false);
            var fbTextRect = feedbackTextObj.AddComponent<RectTransform>();
            fbTextRect.anchorMin = Vector2.zero;
            fbTextRect.anchorMax = Vector2.one;
            fbTextRect.offsetMin = new Vector2(16, 8);
            fbTextRect.offsetMax = new Vector2(-16, -8);
            var fbTmp = feedbackTextObj.AddComponent<TextMeshProUGUI>();
            fbTmp.text = "Пояснение ответа...";
            fbTmp.fontSize = 20;
            fbTmp.alignment = TextAlignmentOptions.MidlineLeft;
            fbTmp.color = Color.white;

            // 7.4 Action Buttons (Bottom Bar)
            // Close Button
            GameObject closeBtnObj = new GameObject("CloseButton");
            closeBtnObj.transform.SetParent(windowObj.transform, false);
            var closeBtnRect = closeBtnObj.AddComponent<RectTransform>();
            closeBtnRect.anchorMin = new Vector2(0.04f, 0.04f);
            closeBtnRect.anchorMax = new Vector2(0.24f, 0.11f);
            closeBtnRect.sizeDelta = Vector2.zero;

            var closeBtnImg = closeBtnObj.AddComponent<Image>();
            closeBtnImg.color = new Color(0.25f, 0.28f, 0.35f, 1f);
            var closeBtn = closeBtnObj.AddComponent<Button>();

            GameObject closeTextObj = new GameObject("Text");
            closeTextObj.transform.SetParent(closeBtnObj.transform, false);
            var closeTextRect = closeTextObj.AddComponent<RectTransform>();
            closeTextRect.anchorMin = Vector2.zero;
            closeTextRect.anchorMax = Vector2.one;
            var closeTmp = closeTextObj.AddComponent<TextMeshProUGUI>();
            closeTmp.text = "Закрыть (Esc)";
            closeTmp.fontSize = 21;
            closeTmp.alignment = TextAlignmentOptions.Center;
            closeTmp.color = Color.white;
            closeTmp.raycastTarget = false;

            // Complete Lesson Button
            GameObject compBtnObj = new GameObject("CompleteLessonButton");
            compBtnObj.transform.SetParent(windowObj.transform, false);
            var compBtnRect = compBtnObj.AddComponent<RectTransform>();
            compBtnRect.anchorMin = new Vector2(0.68f, 0.04f);
            compBtnRect.anchorMax = new Vector2(0.96f, 0.11f);
            compBtnRect.sizeDelta = Vector2.zero;

            var compBtnImg = compBtnObj.AddComponent<Image>();
            compBtnImg.color = new Color(0.15f, 0.65f, 0.35f, 1f);
            var compBtn = compBtnObj.AddComponent<Button>();

            GameObject compTextObj = new GameObject("Text");
            compTextObj.transform.SetParent(compBtnObj.transform, false);
            var compTextRect = compTextObj.AddComponent<RectTransform>();
            compTextRect.anchorMin = Vector2.zero;
            compTextRect.anchorMax = Vector2.one;
            var compTmp = compTextObj.AddComponent<TextMeshProUGUI>();
            compTmp.text = "Завершить урок";
            compTmp.fontSize = 21;
            compTmp.fontStyle = FontStyles.Bold;
            compTmp.alignment = TextAlignmentOptions.Center;
            compTmp.color = Color.white;
            compTmp.raycastTarget = false;

            // Bind Serialized References
            SerializedObject so = new SerializedObject(lessonUI);
            so.FindProperty("windowPanel").objectReferenceValue = windowObj;
            so.FindProperty("promptPanel").objectReferenceValue = promptObj;
            so.FindProperty("quizContainer").objectReferenceValue = quizCont;
            so.FindProperty("bugContainer").objectReferenceValue = bugCont;
            so.FindProperty("feedbackPanel").objectReferenceValue = feedbackObj;

            so.FindProperty("titleText").objectReferenceValue = titleTmp;
            so.FindProperty("theoryText").objectReferenceValue = theoryTmp;
            so.FindProperty("promptText").objectReferenceValue = promptTmp;
            so.FindProperty("quizQuestionText").objectReferenceValue = quizQTmp;
            so.FindProperty("bugTaskText").objectReferenceValue = bugTTmp;
            so.FindProperty("feedbackText").objectReferenceValue = fbTmp;

            so.FindProperty("quizOptionsParent").objectReferenceValue = quizOpts.transform;
            so.FindProperty("bugLinesParent").objectReferenceValue = bugLines.transform;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("completeLessonButton").objectReferenceValue = compBtn;
            so.FindProperty("feedbackBackground").objectReferenceValue = feedbackBg;
            so.FindProperty("hudProgressText").objectReferenceValue = hudTmp;
            so.ApplyModifiedProperties();

            // Set default active states
            windowObj.SetActive(false);
            promptObj.SetActive(false);
            feedbackObj.SetActive(false);

            Selection.activeGameObject = canvasObj;
            EditorUtility.SetDirty(canvasObj);

            Debug.Log("🎉 [Jois] Canvas с UI Урока и HUD успешно создан и сконфигурирован!");
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string full = $"{parent}/{folderName}";
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static Material GetOrCreateMaterial(string assetPath, Color color, bool emissive = false)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }

            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.2f);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.5f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh GetOrCreateGableRoofMesh(string assetPath)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh != null) return mesh;

            mesh = new Mesh { name = "GableRoof" };
            // Front-gabled pitched roof with slight overhang (ridge along Z)
            Vector3 fl = new Vector3(-0.58f, 0f, 0.58f);
            Vector3 fr = new Vector3(0.58f, 0f, 0.58f);
            Vector3 bl = new Vector3(-0.58f, 0f, -0.58f);
            Vector3 br = new Vector3(0.58f, 0f, -0.58f);
            Vector3 ft = new Vector3(0f, 0.55f, 0.58f);
            Vector3 bt = new Vector3(0f, 0.55f, -0.58f);

            // Flat-shaded vertices per face so normals are crisp
            Vector3[] verts = new Vector3[]
            {
                // Front gable (+Z)
                fl, ft, fr,
                // Back gable (-Z)
                br, bt, bl,
                // Left slope (-X)
                bl, bt, ft, fl,
                // Right slope (+X)
                fr, ft, bt, br,
                // Bottom
                bl, fl, fr, br
            };

            int[] tris = new int[]
            {
                // Front
                0, 1, 2,
                // Back
                3, 4, 5,
                // Left slope
                6, 7, 8,  6, 8, 9,
                // Right slope
                10, 11, 12,  10, 12, 13,
                // Bottom
                14, 15, 16,  14, 16, 17
            };

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        private static Mesh GetOrCreateDiamondMesh(string assetPath)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh != null) return mesh;

            mesh = new Mesh { name = "DiamondBeacon" };
            Vector3 top = new Vector3(0f, 1f, 0f);
            Vector3 bot = new Vector3(0f, -1f, 0f);
            Vector3 p0 = new Vector3(0f, 0f, 1f);
            Vector3 p1 = new Vector3(1f, 0f, 0f);
            Vector3 p2 = new Vector3(0f, 0f, -1f);
            Vector3 p3 = new Vector3(-1f, 0f, 0f);

            Vector3[] verts = new Vector3[]
            {
                top, p1, p0,
                top, p2, p1,
                top, p3, p2,
                top, p0, p3,
                bot, p0, p1,
                bot, p1, p2,
                bot, p2, p3,
                bot, p3, p0
            };

            int[] tris = new int[24];
            for (int i = 0; i < 24; i++) tris[i] = i;

            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        [MenuItem("Tools/Jois/2. Создать деревню из 10 домиков (Village Setup)", false, 2)]
        [MenuItem("Window/Jois/2. Создать деревню из 10 домиков (Village Setup)", false, 2)]
        public static void CreateVillageOfHouses()
        {
            EnsureFolder("Assets", "Data");
            EnsureFolder("Assets/Data", "Village");

            Mesh roofMesh = GetOrCreateGableRoofMesh("Assets/Data/Village/GableRoof.asset");
            Mesh diamondMesh = GetOrCreateDiamondMesh("Assets/Data/Village/DiamondBeacon.asset");

            // Remove old placeholder test house if still in scene
            GameObject oldTestHouse = GameObject.Find("House_Lesson_1");
            if (oldTestHouse != null)
            {
                Undo.DestroyObjectImmediate(oldTestHouse);
            }

            // Expand and color ground Plane so all 10 houses sit on green grass
            Material grassMat = GetOrCreateMaterial("Assets/Data/Village/GrassMat.mat", new Color(0.28f, 0.52f, 0.25f));
            GameObject groundPlane = GameObject.Find("Plane");
            if (groundPlane != null)
            {
                Undo.RecordObject(groundPlane.transform, "Expand Ground Plane");
                if (groundPlane.transform.localScale.x < 10f)
                {
                    groundPlane.transform.localScale = new Vector3(12f, 1f, 12f);
                }
                var planeRend = groundPlane.GetComponent<Renderer>();
                if (planeRend != null) planeRend.sharedMaterial = grassMat;
            }

            // Find or create parent
            GameObject villageParent = GameObject.Find("Village_Houses");
            if (villageParent != null)
            {
                Undo.DestroyObjectImmediate(villageParent);
            }
            villageParent = new GameObject("Village_Houses");
            Undo.RegisterCreatedObjectUndo(villageParent, "Create Village Houses");

            // Shared persistent materials
            Material wallMat = GetOrCreateMaterial("Assets/Data/Village/WallMat.mat", new Color(0.93f, 0.89f, 0.80f));
            Material plinthMat = GetOrCreateMaterial("Assets/Data/Village/PlinthMat.mat", new Color(0.42f, 0.44f, 0.48f));
            Material doorMat = GetOrCreateMaterial("Assets/Data/Village/DoorMat.mat", new Color(0.36f, 0.22f, 0.13f));
            Material signBoardMat = GetOrCreateMaterial("Assets/Data/Village/SignBoardMat.mat", new Color(0.16f, 0.18f, 0.24f));
            Material windowMat = GetOrCreateMaterial("Assets/Data/Village/WindowMat.mat", new Color(1f, 0.88f, 0.48f), true);
            Material beaconMat = GetOrCreateMaterial("Assets/Data/Village/BeaconMat.mat", new Color(0.2f, 0.95f, 0.45f), true);
            Material lockMat = GetOrCreateMaterial("Assets/Data/Village/LockMat.mat", new Color(0.92f, 0.22f, 0.22f), true);
            Material trunkMat = GetOrCreateMaterial("Assets/Data/Village/TrunkMat.mat", new Color(0.38f, 0.25f, 0.14f));
            Material leavesMat = GetOrCreateMaterial("Assets/Data/Village/LeavesMat.mat", new Color(0.18f, 0.45f, 0.20f));

            // Setup roof colors for visual variety
            Color[] roofColors = new Color[]
            {
                new Color(0.22f, 0.48f, 0.78f), // Blue
                new Color(0.80f, 0.40f, 0.22f), // Orange
                new Color(0.28f, 0.62f, 0.36f), // Green
                new Color(0.66f, 0.26f, 0.48f), // Purple
                new Color(0.85f, 0.66f, 0.20f), // Yellow
                new Color(0.20f, 0.64f, 0.68f), // Cyan
                new Color(0.76f, 0.26f, 0.26f), // Red
                new Color(0.42f, 0.38f, 0.72f), // Indigo
                new Color(0.38f, 0.60f, 0.28f), // Lime
                new Color(0.88f, 0.76f, 0.24f)  // Gold Final
            };

            for (int i = 0; i < 10; i++)
            {
                int levelNum = i + 1;

                // Arrange houses in a semi-circular pleasant village street
                float angle = (i - 4.5f) * 16f * Mathf.Deg2Rad;
                float radius = 32f;
                float x = Mathf.Sin(angle) * radius;
                float z = Mathf.Cos(angle) * radius - 15f;

                GameObject house = GameObject.CreatePrimitive(PrimitiveType.Cube);
                house.name = $"House_Level_{levelNum}";
                house.transform.SetParent(villageParent.transform, false);
                house.transform.position = new Vector3(x, 1.6f, z);
                house.transform.localScale = new Vector3(4.2f, 3.2f, 4.2f);
                // Keep house strictly upright, with +Z facing center (0, 1.6, 0)
                house.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.6f, 0f) - house.transform.position);
                house.GetComponent<Renderer>().sharedMaterial = wallMat;

                // Stone base plinth
                GameObject plinth = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plinth.name = "Plinth";
                plinth.transform.SetParent(house.transform, false);
                plinth.transform.localPosition = new Vector3(0f, -0.45f, 0f);
                plinth.transform.localScale = new Vector3(1.05f, 0.12f, 1.05f);
                plinth.GetComponent<Renderer>().sharedMaterial = plinthMat;
                Object.DestroyImmediate(plinth.GetComponent<Collider>());

                // Pitched Gable Roof
                GameObject roof = new GameObject("Roof");
                roof.transform.SetParent(house.transform, false);
                roof.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                roof.AddComponent<MeshFilter>().sharedMesh = roofMesh;
                roof.AddComponent<MeshRenderer>().sharedMaterial = GetOrCreateMaterial($"Assets/Data/Village/RoofMat_{levelNum}.mat", roofColors[i]);

                // Door (+Z front face)
                GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
                door.name = "Door";
                door.transform.SetParent(house.transform, false);
                door.transform.localPosition = new Vector3(0f, -0.20f, 0.505f);
                door.transform.localScale = new Vector3(0.28f, 0.54f, 0.04f);
                door.GetComponent<Renderer>().sharedMaterial = doorMat;
                Object.DestroyImmediate(door.GetComponent<Collider>());

                // Porch step
                GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                step.name = "PorchStep";
                step.transform.SetParent(house.transform, false);
                step.transform.localPosition = new Vector3(0f, -0.46f, 0.57f);
                step.transform.localScale = new Vector3(0.38f, 0.08f, 0.18f);
                step.GetComponent<Renderer>().sharedMaterial = plinthMat;
                Object.DestroyImmediate(step.GetComponent<Collider>());

                // Two cozy front windows
                for (int w = -1; w <= 1; w += 2)
                {
                    GameObject win = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    win.name = w < 0 ? "Window_Left" : "Window_Right";
                    win.transform.SetParent(house.transform, false);
                    win.transform.localPosition = new Vector3(w * 0.30f, 0.04f, 0.505f);
                    win.transform.localScale = new Vector3(0.18f, 0.22f, 0.03f);
                    win.GetComponent<Renderer>().sharedMaterial = windowMat;
                    Object.DestroyImmediate(win.GetComponent<Collider>());
                }

                // Signboard background plaque above door
                GameObject signBg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                signBg.name = "SignBoard";
                signBg.transform.SetParent(house.transform, false);
                signBg.transform.localPosition = new Vector3(0f, 0.27f, 0.515f);
                signBg.transform.localScale = new Vector3(0.46f, 0.16f, 0.04f);
                signBg.GetComponent<Renderer>().sharedMaterial = signBoardMat;
                Object.DestroyImmediate(signBg.GetComponent<Collider>());

                // 3D Level Sign text in front of plaque
                GameObject signObj = new GameObject("LevelSign");
                signObj.transform.SetParent(house.transform, false);
                signObj.transform.localPosition = new Vector3(0f, 0.27f, 0.542f);
                signObj.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                signObj.transform.localScale = new Vector3(0.24f, 0.31f, 0.24f);
                var signTmp = signObj.AddComponent<TextMeshPro>();
                signTmp.rectTransform.sizeDelta = new Vector2(1.8f, 0.45f);
                signTmp.text = $"Урок {levelNum}";
                signTmp.fontSize = 3.0f;
                signTmp.fontStyle = FontStyles.Bold;
                signTmp.alignment = TextAlignmentOptions.Center;
                signTmp.color = Color.white;

                // Entrance Trigger (in front of the door on +Z)
                GameObject triggerObj = new GameObject("EntranceTrigger");
                triggerObj.transform.SetParent(house.transform, false);
                triggerObj.transform.localPosition = new Vector3(0f, -0.2f, 0.78f);
                triggerObj.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);

                var boxCol = triggerObj.AddComponent<BoxCollider>();
                boxCol.isTrigger = true;
                boxCol.size = new Vector3(1.2f, 1.2f, 1.0f);

                var trigger = triggerObj.AddComponent<HouseTrigger>();

                // Active Beacon (Sleek floating diamond marker above roof)
                GameObject beacon = new GameObject("ActiveBeacon");
                beacon.transform.SetParent(house.transform, false);
                beacon.transform.localPosition = new Vector3(0f, 1.38f, 0f);
                beacon.transform.localScale = new Vector3(0.16f, 0.26f, 0.16f);
                beacon.AddComponent<MeshFilter>().sharedMesh = diamondMesh;
                beacon.AddComponent<MeshRenderer>().sharedMaterial = beaconMat;
                beacon.SetActive(levelNum == 1);

                // Lock Visual (Red lock indicator on the front door)
                GameObject lockVis = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lockVis.name = "LockVisual";
                lockVis.transform.SetParent(house.transform, false);
                lockVis.transform.localPosition = new Vector3(0f, -0.18f, 0.54f);
                lockVis.transform.localScale = new Vector3(0.16f, 0.18f, 0.06f);
                lockVis.GetComponent<Renderer>().sharedMaterial = lockMat;
                Object.DestroyImmediate(lockVis.GetComponent<Collider>());
                lockVis.SetActive(levelNum > 1);

                // Serialized link in HouseTrigger
                SerializedObject so = new SerializedObject(trigger);
                so.FindProperty("lessonNumber").intValue = levelNum;
                so.FindProperty("lessonTitle").stringValue = $"Урок {levelNum}";
                so.FindProperty("activeBeacon").objectReferenceValue = beacon;
                so.FindProperty("lockVisual").objectReferenceValue = lockVis;

                // Try to auto-link LessonData asset if already created
                string assetPath = $"Assets/Data/Lessons/LessonData_Level{levelNum}.asset";
                var lessonAsset = AssetDatabase.LoadAssetAtPath<LessonData>(assetPath);
                if (lessonAsset != null)
                {
                    so.FindProperty("lessonData").objectReferenceValue = lessonAsset;
                }

                so.ApplyModifiedProperties();

                // Add a cozy tree between houses (for i < 9)
                if (i < 9)
                {
                    float treeAngle = ((i + 0.5f) - 4.5f) * 16f * Mathf.Deg2Rad;
                    float treeRadius = 35f;
                    float tx = Mathf.Sin(treeAngle) * treeRadius;
                    float tz = Mathf.Cos(treeAngle) * treeRadius - 15f;

                    GameObject tree = new GameObject($"Tree_{i + 1}");
                    tree.transform.SetParent(villageParent.transform, false);
                    tree.transform.position = new Vector3(tx, 0f, tz);

                    GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    trunk.name = "Trunk";
                    trunk.transform.SetParent(tree.transform, false);
                    trunk.transform.localPosition = new Vector3(0f, 1.1f, 0f);
                    trunk.transform.localScale = new Vector3(0.45f, 1.1f, 0.45f);
                    trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

                    GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    crown.name = "Crown";
                    crown.transform.SetParent(tree.transform, false);
                    crown.transform.localPosition = new Vector3(0f, 2.8f, 0f);
                    crown.transform.localScale = new Vector3(2.4f, 2.6f, 2.4f);
                    crown.GetComponent<Renderer>().sharedMaterial = leavesMat;
                    Object.DestroyImmediate(crown.GetComponent<Collider>());
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Jois] Деревня из 10 уютных домиков с двускатными крышами, окнами, табличками и деревьями создана!");
        }

        [MenuItem("Tools/Jois/3. Сгенерировать все 10 ассетов уроков C++ (ScriptableObjects)", false, 3)]
        [MenuItem("Window/Jois/3. Сгенерировать все 10 ассетов уроков C++ (ScriptableObjects)", false, 3)]
        public static void GenerateAllLessonAssets()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data"))
            {
                AssetDatabase.CreateFolder("Assets", "Data");
            }
            if (!AssetDatabase.IsValidFolder("Assets/Data/Lessons"))
            {
                AssetDatabase.CreateFolder("Assets/Data", "Lessons");
            }

            // Level 1: Quiz
            CreateOrUpdateLesson(1, "Урок 1: Врата C++",
                "Любая исполняемая программа на C++ обязана содержать точку входа — функцию main().\n\n" +
                "Директива #include <iostream> подключает заголовочный файл для работы со стандартными потоками вывода (std::cout) и ввода (std::cin).\n\n" +
                "Инструкция return 0; сигнализирует операционной системе, что программа завершилась успешно.",
                LessonType.Quiz,
                "С какой функции операционная система всегда начинает выполнение программы на C++?",
                new string[] { "start()", "int main()", "program()" },
                1,
                "Стандарт языка C++ строго определяет функцию int main() как обязательную точку входа в программу.",
                "", new string[0], 0, "", "");

            // Level 2: FindBug
            CreateOrUpdateLesson(2, "Урок 2: Лавка типов",
                "Язык C++ — язык со статической строгой типизацией. Переменная каждого типа может хранить только совместимые с ней значения:\n\n" +
                "• int — целые числа (42, -5)\n" +
                "• double / float — числа с плавающей точкой (3.14)\n" +
                "• char — одиночный символ в одинарных кавычках ('A')\n" +
                "• bool — логическое значение (true / false)\n\n" +
                "Двойные кавычки (\"...\") задают строковый литерал, а не одиночный символ char!",
                LessonType.FindBug,
                "", new string[0], 0, "",
                "Найдите строку с некорректным присваиванием типа данных:",
                new string[] {
                    "1: #include <iostream>",
                    "2: int main() {",
                    "3:     int age = 19;",
                    "4:     double gpa = 4.75;",
                    "5:     char group = \"A\";",
                    "6:     bool isStudent = true;",
                    "7:     return 0;",
                    "8: }"
                },
                4, // 0-based index corresponding to line 5
                "Для типа char используются одинарные кавычки ('A'). Двойные кавычки задают строку!",
                "Обратите внимание на типы кавычек для переменной символьного типа char.");

            // Level 3: Quiz
            CreateOrUpdateLesson(3, "Урок 3: Почта ввода-вывода",
                "Для вывода данных на экран используется поток std::cout в паре с оператором вставки << (стрелки направлены к экрану).\n\n" +
                "Для считывания данных с клавиатуры используется поток std::cin с оператором извлечения >> (стрелки направлены в переменную).\n\n" +
                "Пример: std::cout << x; // Вывод x\nstd::cin >> x; // Ввод x",
                LessonType.Quiz,
                "Какой оператор используется для передачи значения переменной в поток вывода std::cout?",
                new string[] { ">>", "<<", "->" },
                1,
                "Оператор << (stream insertion) направляет поток данных в std::cout.",
                "", new string[0], 0, "", "");

            // Level 4: FindBug
            CreateOrUpdateLesson(4, "Урок 4: Развилка решений",
                "В языке C++ оператор = — это оператор присваивания, а оператор == — оператор проверки на равенство.\n\n" +
                "Написание if (x = 5) не сравнивает x с 5, а записывает 5 в x, возвращая true.\n" +
                "Всегда используйте == для проверки равенства двух значений!",
                LessonType.FindBug,
                "", new string[0], 0, "",
                "Найдите логическую ошибку в проверке условия:",
                new string[] {
                    "1: #include <iostream>",
                    "2: int main() {",
                    "3:     int score = 100;",
                    "4:     if (score = 100) {",
                    "5:         std::cout << \"Победа!\";",
                    "6:     }",
                    "7:     return 0;",
                    "8: }"
                },
                3, // line 4
                "В условии if случайно использовано присваивание (=) вместо проверки на равенство (==).",
                "Проверьте, действительно ли происходит сравнение или же это присваивание.");

            // Level 5: Quiz
            CreateOrUpdateLesson(5, "Урок 5: Мельница циклов",
                "Цикл for состоит из трёх секций:\nfor (инициализация; условие; шаг) { тело_цикла; }\n\n" +
                "Если счетчик начинает с 0 и цикл идет пока i < 5, то i последовательно примет значения: 0, 1, 2, 3, 4.\n" +
                "При i = 5 условие 5 < 5 станет ложным, и цикл остановится.",
                LessonType.Quiz,
                "Сколько раз выполнится тело цикла for (int i = 0; i < 5; i++)?",
                new string[] { "4 раза", "5 раз", "6 раз" },
                1,
                "Цикл выполнится ровно 5 раз: для значений i = 0, 1, 2, 3, 4.",
                "", new string[0], 0, "", "");

            // Level 6: FindBug
            CreateOrUpdateLesson(6, "Урок 6: Склад массивов",
                "Массивы в C++ индексируются строго с нуля (0).\n\n" +
                "Массив размера N (например, int numbers[5]) содержит элементы с индексами от 0 до N - 1 (то есть 0, 1, 2, 3, 4).\n\n" +
                "Обращение к numbers[5] является выходом за границы массива!",
                LessonType.FindBug,
                "", new string[0], 0, "",
                "Найдите строку с выходом за пределы массива:",
                new string[] {
                    "1: #include <iostream>",
                    "2: int main() {",
                    "3:     int numbers[5] = {10, 20, 30, 40, 50};",
                    "4:     std::cout << numbers[0] << std::endl;",
                    "5:     std::cout << numbers[5] << std::endl;",
                    "6:     return 0;",
                    "7: }"
                },
                4, // line 5
                "В массиве из 5 элементов допустимы только индексы 0..4. Обращение к numbers[5] ошибочно!",
                "Помните: если массив размера 5, максимальный допустимый индекс равен 4.");

            // Level 7: Quiz
            CreateOrUpdateLesson(7, "Урок 7: Библиотека строк",
                "В C++ класс std::string из заголовочного файла <string> представляет удобную работу с текстом.\n\n" +
                "Для получения длины строки (количества символов) используются методы .length() или .size().\n\n" +
                "Строки можно складывать через оператор +, выполняя конкатенацию.",
                LessonType.Quiz,
                "Какой метод класса std::string возвращает количество символов в строке?",
                new string[] { ".count()", ".length()", ".sizeof()" },
                1,
                "Методы .length() и .size() в std::string являются синонимами и возвращают текущую длину строки.",
                "", new string[0], 0, "", "");

            // Level 8: FindBug
            CreateOrUpdateLesson(8, "Урок 8: Мастерская функций",
                "Если функция объявлена с возвращаемым типом, отличным от void (например, int, double, bool), она обязана вернуть значение соответствующего типа через оператор return.\n\n" +
                "Отсутствие return в не-void функции приводит к непредсказуемым ошибкам!",
                LessonType.FindBug,
                "", new string[0], 0, "",
                "Найдите ошибку в теле функции:",
                new string[] {
                    "1: #include <iostream>",
                    "2: int multiply(int a, int b) {",
                    "3:     int result = a * b;",
                    "4: }",
                    "5: int main() {",
                    "6:     int val = multiply(4, 5);",
                    "7:     return 0;",
                    "8: }"
                },
                2, // line 3/4 missing return
                "Функция multiply имеет тип возврата int, но в ее теле отсутствует оператор return result;!",
                "Проверьте, возвращает ли функция multiply посчитанное значение.");

            // Level 9: Quiz
            CreateOrUpdateLesson(9, "Урок 9: Башня Памяти",
                "Указатель (например, int* ptr) — это переменная, хранящая адрес ячейки памяти другого объекта.\n\n" +
                "• Оператор & (взятие адреса): ptr = &x;\n" +
                "• Оператор * (разыменование): *ptr возвращает значение переменной x, хранящейся по этому адресу.",
                LessonType.Quiz,
                "Что возвращает операция разыменования *ptr, если ptr хранит адрес переменной x = 42?",
                new string[] { "Адрес памяти переменной x", "Значение 42", "null" },
                1,
                "Операция разыменования *ptr переходит по адресу памяти и возвращает само значение переменной (42).",
                "", new string[0], 0, "", "");

            // Level 10: FindBug
            CreateOrUpdateLesson(10, "Урок 10: Финальный Экзамен",
                "Память, выделенная оператором new[] (для динамических массивов), обязана освобождаться соответствующим оператором delete[].\n\n" +
                "Использование одиночного delete вместо delete[] для массива приводит к утечкам памяти и повреждению кучи (Heap Corruption)!",
                LessonType.FindBug,
                "", new string[0], 0, "",
                "Найдите ошибку освобождения динамической памяти:",
                new string[] {
                    "1: #include <iostream>",
                    "2: void processData() {",
                    "3:     int* array = new int[100];",
                    "4:     array[0] = 42;",
                    "5:     delete array;",
                    "6: }",
                    "7: int main() {",
                    "8:     processData();",
                    "9:     return 0;",
                    "10: }"
                },
                4, // line 5
                "Массив был создан через new int[100], поэтому удаляться обязан через delete[] array;!",
                "Посмотрите, как выделялся массив (new[]) и как он удаляется.");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("🎉 [Jois] Все 10 ассетов уроков C++ успешно созданы в Assets/Data/Lessons/!");
        }

        private static void CreateOrUpdateLesson(int num, string title, string theory, LessonType type,
            string qQuestion, string[] qAnswers, int correctQ, string qExpl,
            string bugTask, string[] codeLines, int bugLine, string bugExpl, string hint)
        {
            string path = $"Assets/Data/Lessons/LessonData_Level{num}.asset";
            var lesson = AssetDatabase.LoadAssetAtPath<LessonData>(path);

            if (lesson == null)
            {
                lesson = ScriptableObject.CreateInstance<LessonData>();
                AssetDatabase.CreateAsset(lesson, path);
            }

            SerializedObject so = new SerializedObject(lesson);
            so.FindProperty("lessonNumber").intValue = num;
            so.FindProperty("lessonTitle").stringValue = title;
            so.FindProperty("theoryText").stringValue = theory;
            so.FindProperty("lessonType").enumValueIndex = (int)type;

            so.FindProperty("quizQuestion").stringValue = qQuestion;
            var answersProp = so.FindProperty("quizAnswers");
            answersProp.arraySize = qAnswers.Length;
            for (int i = 0; i < qAnswers.Length; i++)
            {
                answersProp.GetArrayElementAtIndex(i).stringValue = qAnswers[i];
            }
            so.FindProperty("correctQuizIndex").intValue = correctQ;
            so.FindProperty("quizExplanation").stringValue = qExpl;

            so.FindProperty("bugTaskDescription").stringValue = bugTask;
            var linesProp = so.FindProperty("codeLines");
            linesProp.arraySize = codeLines.Length;
            for (int i = 0; i < codeLines.Length; i++)
            {
                linesProp.GetArrayElementAtIndex(i).stringValue = codeLines[i];
            }
            so.FindProperty("bugLineIndex").intValue = bugLine;
            so.FindProperty("bugExplanation").stringValue = bugExpl;
            so.FindProperty("generalHint").stringValue = hint;

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(lesson);
        }
    }
}
#endif
