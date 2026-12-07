using UnityEngine;

// KOWAKAWA (こわかわ, "scary-cute") — a haunted pet. Raise a kitten for one evening. At midnight you see what it really is.
// Everything (camera, device, screen) is created by this script, so the scene only needs
// one empty GameObject with this component on it.
public class HauntedPetGame : MonoBehaviour
{
    // =====================  EDIT WORDS & TUNING HERE  =====================
    public static string Title = "KOWAKAWA";
    const float DayLength = 40f;            // seconds of "evening" before midnight
    const int TotalEndings = 5;

    static readonly string[] CreepyLines = {
        "HELLO?", "WHO ARE YOU?", "I CAN SEE YOU", "DON'T TURN\nOFF THE LIGHT",
        "IT'S LATE", "STAY WITH ME", "ARE YOU\nSTILL THERE?", "LOOK BEHIND\nYOU",
    };
    static readonly string[] OddFeed = { "...NOT THIS", "I WANT\nSOMETHING ELSE" };
    static readonly string[] OddPlay = { "HEHEHE", "AGAIN. AGAIN." };
    static readonly string[] OddSleep = { "DON'T SLEEP", "I'LL WATCH\nYOU SLEEP" };

    struct Ending { public string name, line; public string[] sprite; }
    static readonly Ending[] Endings = {
        new Ending { name = "GREEDY GHOST", line = "MORE...",                         sprite = Art.FormGreedy },
        new Ending { name = "LITTLE IMP",   line = "BYE BYE!",                        sprite = Art.FormImp },
        new Ending { name = "CLEAR GHOST",  line = "GOOD NIGHT. SEE YOU TOMORROW.",   sprite = Art.FormClear },
        new Ending { name = "LITTLE ANGEL", line = "THANK YOU FOR RAISING ME.",       sprite = Art.FormAngel },
        new Ending { name = "???",          line = "MY TURN TO RAISE YOU.",           sprite = Art.FormEye },
    };

    // ---- GHOST MEMORY: a pet you neglected comes back as a ghost in your next runs ----
    const int NeglectBelow = 8;             // fewer actions than this in one evening = neglected
    const int MaxGhosts = 3;
    static readonly string[] GhostLines = { "YOU FORGOT ME", "REMEMBER ME?", "I WAS HERE FIRST", "DON'T FORGET\nTHIS ONE" };
    // ======================================================================

    enum Phase { Title, HowTo, Hatch, Day, Midnight, Ending }
    Animal pet = Animals.All[0];
    int petIndex;
    int ghostCount; int[] ghostPets = new int[MaxGhosts];
    string ghostNote;                       // shown on the ending card ("IT WILL REMEMBER" / "ONE CAN REST NOW")
    bool shownHelp;
    Phase phase = Phase.Title;
    float phaseT;

    const int W = 96, H = 96, FloorY = 86;
    PixelCanvas scr;
    Texture2D worldDay, worldNight;
    Device dev;
    Camera cam;
    GrainEffect grain;
    Sfx sfx;

    // pet + day state
    int[] stats = new int[3];
    int busy = -1; float busyT;
    float petX = 40, petTarget = 40, petWait; bool petFlip;
    float blinkT = 2f;
    float eventCD = 6f;
    string msg; float msgT;
    string petSays; float petSaysT;
    float flickerT, lightsOutT, stareT, windowGhostT, staticT, clockGlitchT;
    float[] btnPress = new float[3];
    float flap;
    int ending;
    bool midnightSwitched, revealed;
    int lastTickMinute = -1;

    // ------------------------------------------------------------------ setup
    void Awake()
    {
        Application.targetFrameRate = 60;
        BuildWorldObjects(null);
        LoadGhosts();
        sfx = gameObject.AddComponent<Sfx>();
        gameObject.AddComponent<CursorAndSparkles>(); // holo cursor + click sparkles
    }

    // Edit mode only (called by the editor script HauntedPetPreview): build the same camera,
    // device and background under `parent`, and draw the title screen once, so the scene
    // can be seen without pressing Play. Nothing here is saved; Play mode is unchanged.
    public void BuildEditPreview(Transform parent)
    {
        BuildWorldObjects(parent);
        phase = Phase.Title;
        UpdateTitle(-1);
        scr.Upload();
        FitBackground();
    }

    // Edit mode only (used by Haunted Pet > Make Cover): after BuildEditPreview, draw a cute,
    // slightly spooky evening moment on the little screen: the pet, a heart, a ghost in the window.
    public Camera StageCoverMoment()
    {
        pet = Animals.All[0];
        phase = Phase.Day; phaseT = DayLength * 0.62f;
        petX = 40; petFlip = false; busy = -1; stareT = 0; blinkT = 3f; lightsOutT = 0; staticT = 0;
        eventCD = 999f; windowGhostT = 1f; msgT = 0;
        petSays = "STAY WITH ME"; petSaysT = 1f;
        UpdateDay(-1, 0f);
        scr.Upload();
        return cam;
    }

    // ---- P = save a 630x500 PNG of the game view (for the itch.io cover). Not in WebGL. ----
    System.Collections.IEnumerator SaveShot()
    {
        yield return new WaitForEndOfFrame();
        var full = ScreenCapture.CaptureScreenshotAsTexture();
        const int OW = 630, OH = 500;
        // crop the middle to the cover's shape, then scale
        float want = OW / (float)OH, have = full.width / (float)full.height;
        Vector2 scale = have > want ? new Vector2(want / have, 1) : new Vector2(1, have / want);
        Vector2 offset = new Vector2((1 - scale.x) / 2, (1 - scale.y) / 2);
        var rt = RenderTexture.GetTemporary(OW, OH, 0);
        Graphics.Blit(full, rt, scale, offset);
        var prev = RenderTexture.active; RenderTexture.active = rt;
        var outTex = new Texture2D(OW, OH, TextureFormat.RGB24, false);
        outTex.ReadPixels(new Rect(0, 0, OW, OH), 0, 0); outTex.Apply();
        RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
        string dir = System.IO.Path.Combine(Application.dataPath, "..", "Screenshots");
        System.IO.Directory.CreateDirectory(dir);
        string file = System.IO.Path.Combine(dir, "shot_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
        System.IO.File.WriteAllBytes(file, outTex.EncodeToPNG());
        Destroy(full); Destroy(outTex);
        Debug.Log("Haunted Pet: saved screenshot " + System.IO.Path.GetFullPath(file));
    }

    // Edit mode only: show the title screen on an already-baked device (nothing is saved).
    public void PaintBakedScreen(DeviceRefs refs)
    {
        Shader.SetGlobalVector("_HP_LightDir", new Vector4(-0.45f, 0.6f, -0.65f, 0));
        scr = new PixelCanvas(W, H);
        phase = Phase.Title;
        UpdateTitle(-1);
        scr.Upload();
        if (refs.screen == null) return;
        var block = new MaterialPropertyBlock();
        refs.screen.GetPropertyBlock(block);
        block.SetTexture("_MainTex", scr.Tex);
        refs.screen.SetPropertyBlock(block);
    }

    // rest pose of the device, so the animation moves around wherever it was placed
    Vector3 rootPos; Quaternion rootRot = Quaternion.identity, wingLRot = Quaternion.identity, wingRRot = Quaternion.identity;
    Vector3[] buttonScale;
    Color shellDay = new Color(1f, 0.62f, 0.82f, 0.38f);

    void RememberRestPose()
    {
        rootPos = dev.root.position; rootRot = dev.root.rotation;
        wingLRot = dev.wingL.localRotation; wingRRot = dev.wingR.localRotation;
        buttonScale = new Vector3[3];
        for (int i = 0; i < 3; i++) buttonScale[i] = dev.buttons[i].localScale;
        bodyScale = dev.body != null ? dev.body.localScale : Vector3.one;

        // the jelly shell can be tapped (the buttons sit in front of it, so they still win the click)
        shellT = dev.body != null ? dev.body.Find("Shell") : null;
        if (shellT != null && Application.isPlaying && shellT.GetComponent<Collider>() == null)
        {
            var mc = shellT.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = shellT.GetComponent<MeshFilter>().sharedMesh;
        }
    }

    // ---- tapping the egg ----
    Vector3 bodyScale = Vector3.one;
    Transform shellT;
    float squashT, hopT;
    const float SquashTime = 0.45f, HopTime = 0.4f;

    void TapEgg()
    {
        squashT = SquashTime;
        if (phase == Phase.Day && busy < 0)
        {
            float p = Mathf.Clamp01(phaseT / DayLength);
            if (p > 0.7f && Random.value < 0.35f)
            {   // late at night it doesn't always like being poked...
                stareT = 0.9f; sfx.Creepy();
                petSays = Random.value < 0.5f ? "DON'T." : "STOP THAT"; petSaysT = 0.9f;
                return;
            }
            hopT = HopTime;
            petSays = Random.value < 0.5f ? "!" : "HEHE"; petSaysT = 0.6f;
        }
        sfx.Boing();
    }

    // Use the real objects baked into the scene (see DeviceRefs).
    void AdoptBaked(DeviceRefs refs)
    {
        cam = refs.cam != null ? refs.cam : Camera.main;
        if (cam == null) cam = new GameObject("Camera").AddComponent<Camera>();
        if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        grain = cam.GetComponent<GrainEffect>();
        if (grain == null) grain = cam.gameObject.AddComponent<GrainEffect>();

        dev = new Device
        {
            root = refs.transform, body = refs.body, wingL = refs.wingL, wingR = refs.wingR,
            screen = refs.screen != null ? refs.screen.transform : null,
        };
        for (int i = 0; i < 3; i++) dev.buttons[i] = refs.buttons[i];
        dev.shellMat = refs.shell.material;        // per-play copy: the saved material stays as you set it
        shellDay = dev.shellMat.GetColor("_Color");
        dev.screenMat = refs.screen.material;
        dev.screenMat.mainTexture = scr.Tex;
        refs.screen.SetPropertyBlock(null);

        worldDay = BuildWorld(false);
        worldNight = BuildWorld(true);
        if (refs.background != null)
        {
            dev.bgMat = refs.background.material;
            dev.bgMat.mainTexture = worldDay;
            bgT = refs.background.transform;
        }
        else dev.bgMat = DeviceBuilder.Mat("HP_Unlit");
        RememberRestPose();
    }

    void BuildWorldObjects(Transform parent)
    {
        bool preview = parent != null;
        Shader.SetGlobalVector("_HP_LightDir", new Vector4(-0.45f, 0.6f, -0.65f, 0));
        scr = new PixelCanvas(W, H);

        var baked = preview ? null : Object.FindFirstObjectByType<DeviceRefs>();
        if (baked != null) { AdoptBaked(baked); return; }

        var camGO = new GameObject("Camera");
        if (preview) camGO.transform.SetParent(parent, false);
        cam = camGO.AddComponent<Camera>();
        cam.transform.position = new Vector3(0, 0.15f, -7.5f);
        cam.fieldOfView = 30f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGO.tag = "MainCamera";
        if (!preview)
        {
            camGO.AddComponent<AudioListener>();
            grain = camGO.AddComponent<GrainEffect>();
        }

        dev = DeviceBuilder.Build(scr.Tex);
        if (preview) dev.root.SetParent(parent, false);

        // world background
        worldDay = BuildWorld(false);
        worldNight = BuildWorld(true);
        var bgMat = DeviceBuilder.Mat("HP_Unlit");
        bgMat.mainTexture = worldDay;
        var bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
        DeviceBuilder.Kill(bg.GetComponent<Collider>());
        if (preview) bg.transform.SetParent(parent, false);
        bg.name = "Background";
        bg.GetComponent<Renderer>().sharedMaterial = bgMat;
        bg.transform.position = new Vector3(0, 0.15f, 6f);
        bg.transform.localScale = new Vector3(14.4f, 7.6f, 1);
        dev.bgMat = bgMat;
        bgT = bg.transform;
        RememberRestPose();
    }

    // ------------------------------------------------------------------ loop
    void Update()
    {
        float dt = Time.deltaTime;
        phaseT += dt;
        int press = ReadInput();
        if (press >= 0 && press < 3) btnPress[press] = 0.15f;

        AnimateDevice(dt);
        TickTimers(dt);
        FitBackground();

        switch (phase)
        {
            case Phase.Title: UpdateTitle(press); break;
            case Phase.HowTo: UpdateHowTo(press); break;
            case Phase.Hatch: UpdateHatch(); break;
            case Phase.Day: UpdateDay(press, dt); break;
            case Phase.Midnight: UpdateMidnight(press); break;
            case Phase.Ending: UpdateEnding(press); break;
        }

        // static noise on the little screen
        if (staticT > 0)
            for (int i = 0; i < 900; i++)
                scr.Set(Random.Range(0, W), Random.Range(0, H), Random.value < 0.5f ? Art.Black : Art.White);

        scr.Upload();
        dev.screenMat.SetFloat("_Invert", flickerT > 0 ? 1f : 0f);
        grain.staticAmount = staticT > 0 ? 0.35f : 0f;

        if (Application.platform != RuntimePlatform.WebGLPlayer && Input.GetKeyDown(KeyCode.P)) StartCoroutine(SaveShot());
    }

    void Go(Phase p) { phase = p; phaseT = 0; }

    Transform bgT;
    // Make the background exactly fill the camera view, whatever the window shape.
    void FitBackground()
    {
        if (bgT == null) return;
        float dist = bgT.position.z - cam.transform.position.z;
        float h = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        bgT.localScale = new Vector3(h * cam.aspect, h, 1);
    }

    // Returns 0 feed, 1 play, 2 sleep, 3 = other key, -1 = nothing
    int ReadInput()
    {
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.LeftArrow)) return Pressed(0);
        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.DownArrow)) return Pressed(1);
        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.RightArrow)) return Pressed(2);
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) return 3;
        if (Input.GetMouseButtonDown(0))
        {
            var ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out var hit, 50f))
            {
                for (int i = 0; i < 3; i++)
                    if (hit.transform == dev.buttons[i]) return Pressed(i);
                if (hit.transform == shellT) TapEgg();
            }
        }
        return -1;
    }

    int Pressed(int i) { sfx.Press(); return i; }

    void TickTimers(float dt)
    {
        msgT -= dt; petSaysT -= dt; flickerT -= dt; lightsOutT -= dt; stareT -= dt;
        windowGhostT -= dt; staticT -= dt; clockGlitchT -= dt; squashT -= dt; hopT -= dt;
        for (int i = 0; i < 3; i++) btnPress[i] -= dt;
    }

    void AnimateDevice(float dt)
    {
        float t = Time.time;
        Vector2 m = new Vector2(Input.mousePosition.x / Mathf.Max(1, Screen.width) - 0.5f, Input.mousePosition.y / Mathf.Max(1, Screen.height) - 0.5f);
        dev.root.rotation = rootRot * Quaternion.Euler(Mathf.Sin(t * 0.9f) * 3f + m.y * 10f, Mathf.Sin(t * 0.6f) * 6f - m.x * 14f, Mathf.Sin(t * 0.7f) * 2f);
        float shake = (phase == Phase.Midnight && phaseT < 2.5f) ? 0.03f : 0f;
        dev.root.position = rootPos + new Vector3(Random.Range(-shake, shake), Mathf.Sin(t * 1.3f) * 0.06f + Random.Range(-shake, shake), 0);

        float target = (phase == Phase.Midnight || phase == Phase.Ending) && ending == 1 ? 1f : 0f;
        flap = Mathf.MoveTowards(flap, target, dt);
        float speed = Mathf.Lerp(2.2f, 14f, flap), amp = Mathf.Lerp(10f, 35f, flap);
        float a = Mathf.Sin(t * speed) * amp;
        dev.wingL.localRotation = wingLRot * Quaternion.Euler(0, a, 0);
        dev.wingR.localRotation = wingRRot * Quaternion.Euler(0, -a, 0);

        for (int i = 0; i < 3; i++)
        {
            var s = buttonScale[i];
            dev.buttons[i].localScale = new Vector3(s.x, btnPress[i] > 0 ? s.y * 0.5f : s.y, s.z);
        }

        // jelly squash-and-stretch after a tap
        if (dev.body != null)
        {
            float k = Mathf.Clamp01(squashT / SquashTime);           // 1 -> 0
            float w = Mathf.Sin((1f - k) * Mathf.PI * 3f) * 0.09f * k;
            dev.body.localScale = new Vector3(bodyScale.x * (1f + w), bodyScale.y * (1f - w), bodyScale.z * (1f + w * 0.5f));
        }
    }

    // ------------------------------------------------------------------ TITLE
    void UpdateTitle(int press)
    {
        DrawRoom(0.55f, false);
        int bob = (int)(Mathf.Sin(Time.time * 3f) * 2f);
        scr.Sprite(Art.Egg, W / 2 - 12, 46 + bob, 2);
        scr.TextBox(Title, W / 2, 6, Art.White, Art.DarkPurple, 1);
        if ((int)(Time.time * 2) % 2 == 0) scr.TextBox("PRESS ANY BUTTON", W / 2, 80, Art.Yellow, Art.DarkPurple);
        scr.TextBox("ENDINGS " + UnlockedCount() + "/" + TotalEndings, W / 2, 16, Art.Pink, Art.DarkPurple);
        if (press >= 0)
        {
            if (!shownHelp) { shownHelp = true; Go(Phase.HowTo); }
            else StartHatch();
        }
    }

    // ------------------------------------------------------------------ HOW TO PLAY
    void UpdateHowTo(int press)
    {
        DrawRoom(0.55f, false);
        scr.RectBlend(3, 3, W - 6, H - 6, Art.Black, 0.85f);
        scr.TextCenter("HOW TO PLAY", W / 2, 7, Art.Yellow);
        scr.TextCenter("TAKE CARE OF ME\nUNTIL MIDNIGHT", W / 2, 18, Art.White);
        scr.TextCenter("A: FEED  S: PLAY\nD: SLEEP", W / 2, 34, Art.Pink);
        scr.TextCenter("WHAT YOU DO MOST\nDECIDES WHAT\nIT BECOMES", W / 2, 48, Art.White);
        scr.TextCenter("5 ENDINGS TO FIND", W / 2, 70, Art.Lavender);
        if (phaseT > 0.6f && (int)(Time.time * 2) % 2 == 0) scr.TextCenter("PRESS ANY BUTTON", W / 2, 84, Art.Yellow);
        if (phaseT > 0.6f && press >= 0) StartHatch();
    }

    void StartHatch()
    {
        stats = new int[3];
        petIndex = Random.Range(0, Animals.All.Length);
        pet = Animals.All[petIndex];
        busy = -1; petX = 40; petTarget = 40; eventCD = 6f; stareT = 0; msgT = 0; petSaysT = 0;
        midnightSwitched = false; revealed = false; flap = 0; ending = -1; lastTickMinute = -1;
        dev.bgMat.mainTexture = worldDay;
        dev.shellMat.SetColor("_Color", shellDay);
        grain.amount = 0.045f;
        grain.tint = Color.white;
        sfx.Hatch();
        Go(Phase.Hatch);
    }

    // ------------------------------------------------------------------ HATCH
    void UpdateHatch()
    {
        float t = phaseT;
        DrawRoom(0f, false);
        if (t < 1.8f)
        {
            float amp = Mathf.Lerp(0f, 4f, t / 1.8f);
            int wob = (int)(Mathf.Sin(t * 30f) * amp);
            int ex = W / 2 - 12 + wob, ey = 50;
            scr.Sprite(Art.Egg, ex, ey, 2);
            // cracks appear
            int cracks = (int)(t / 1.8f * 10);
            int cx = ex + 4, cy = ey + 12;
            for (int i = 0; i < cracks; i++)
            {
                cx += 2; cy += (i % 2 == 0) ? -2 : 2;
                scr.Rect(cx, cy, 2, 2, Art.Outline);
            }
        }
        else
        {
            if (t < 1.95f) scr.Clear(Art.White);
            else
            {
                DrawPet(pet.idle, 0);
                scr.TextBox("IT'S A " + pet.name + "!", W / 2, 14, Art.White, Art.DarkPurple);
            }
        }
        if (t > 3.0f)
        {
            Go(Phase.Day);
            if (ghostCount > 0) { msg = GhostLines[Random.Range(0, GhostLines.Length)]; msgT = 2.2f; sfx.Creepy(); }
        }
    }

    // ------------------------------------------------------------------ DAY
    void UpdateDay(int press, float dt)
    {
        float t = phaseT, p = Mathf.Clamp01(t / DayLength);
        if (t >= DayLength) { StartMidnight(); return; }

        // clock ticks get louder near the end
        int minute = (int)(p * 359);
        if (p > 0.75f && minute / 10 != lastTickMinute / 10) { sfx.Tick(); }
        lastTickMinute = minute;

        // --- actions ---
        if (press >= 0 && press < 3 && busy < 0 && stareT <= 0)
        {
            busy = press; busyT = press == 2 ? 1.6f : 1.3f;
            stats[press]++;
            if (press == 0) sfx.Feed(); else if (press == 1) sfx.Play(); else sfx.Sleep();
            if (p > 0.55f && Random.value < 0.35f)
            {
                var pool = press == 0 ? OddFeed : press == 1 ? OddPlay : OddSleep;
                petSays = pool[Random.Range(0, pool.Length)]; petSaysT = 1.4f;
            }
        }
        if (busy >= 0) { busyT -= dt; if (busyT <= 0) busy = -1; }

        // --- wandering ---
        if (busy < 0 && stareT <= 0)
        {
            petWait -= dt;
            if (Mathf.Abs(petX - petTarget) < 0.5f)
            {
                if (petWait <= 0) { petTarget = Random.Range(4f, W - 36f); petWait = Random.Range(0.6f, 2f); }
            }
            else
            {
                petFlip = petTarget < petX;
                petX = Mathf.MoveTowards(petX, petTarget, 12f * dt);
            }
        }

        // --- creepy events, more often as night falls ---
        eventCD -= dt;
        if (eventCD <= 0 && t > 5f)
        {
            eventCD = Mathf.Lerp(6f, 1.8f, p) + Random.Range(0f, 1.5f);
            RollEvent(p);
        }

        // --- draw ---
        bool sleeping = busy == 2;
        DrawRoom(p, windowGhostT > 0);
        if (busy == 0) scr.Sprite(Art.Bowl, (int)petX + (petFlip ? -12 : 30), FloorY - 5, 1);
        if (busy == 1)
        {
            int by = FloorY - 5 - (int)(Mathf.Abs(Mathf.Sin(busyT * 7f)) * 16f);
            scr.Sprite(Art.Ball, (int)petX + (petFlip ? -8 : 34), by, 1);
        }

        string[] frame = pet.idle;
        int jump = 0;
        blinkT -= dt;
        if (blinkT < 0) { if (blinkT < -0.15f) blinkT = Random.Range(1.5f, 4f); else frame = pet.blink; }
        if (busy == 0) frame = ((int)(busyT * 8) % 2 == 0) ? pet.eat : pet.blink;
        if (busy == 1) jump = (int)(Mathf.Abs(Mathf.Sin(busyT * 7f)) * 6f);
        if (hopT > 0) jump = Mathf.Max(jump, (int)(Mathf.Sin((1f - hopT / HopTime) * Mathf.PI) * 6f));
        if (sleeping) frame = pet.blink;
        if (stareT > 0) frame = pet.stare;
        DrawPet(frame, jump, stareT > 0 ? false : petFlip);

        if (busy == 0 || busy == 1) scr.Sprite(Art.Heart, (int)petX + 14, 44 - (int)((1.3f - busyT) * 8), 1);
        if (sleeping)
        {
            scr.Darken(Art.NightBlue, 0.45f);
            int zy = 46 - (int)((1.6f - busyT) * 8);
            scr.Text("Z", (int)petX + 26, zy, Art.White);
            scr.Text("z", (int)petX + 31, zy - 6, Art.White);
        }
        if (lightsOutT > 0)
        {
            scr.Clear(new Color32(8, 4, 12, 255));
            int ex = (int)petX, ey = FloorY - 32;
            scr.Rect(ex + 6, ey + 15, 2, 2, Art.White);
            scr.Rect(ex + 22, ey + 15, 2, 2, Art.White);
        }

        if (petSaysT > 0) scr.TextBox(petSays, Mathf.Clamp((int)petX + 16, 26, W - 26), 30, Art.White, Art.HotPink);
        if (msgT > 0) scr.TextBox(msg, W / 2 + Random.Range(-1, 2), 34 + Random.Range(-1, 2), Art.Pink, Art.Black);

        DrawClock(p);
        DrawButtonIcons();
    }

    void RollEvent(float p)
    {
        // pick from what is allowed at this time of night
        for (int tries = 0; tries < 8; tries++)
        {
            int e = Random.Range(0, 6);
            if (e == 0 && p > 0.12f) { flickerT = 0.09f; sfx.Static(); return; }
            if (e == 1 && p > 0.25f && busy < 0) { stareT = Random.Range(1.2f, 2.2f); sfx.Creepy(); return; }
            if (e == 2 && p > 0.3f) { msg = CreepyLines[Random.Range(0, CreepyLines.Length)]; msgT = 1.7f; sfx.Creepy(); return; }
            if (e == 3 && p > 0.5f) { lightsOutT = 0.7f; sfx.Static(); return; }
            if (e == 4 && p > 0.4f) { windowGhostT = 1.1f; return; }
            if (e == 5 && p > 0.6f) { staticT = 0.35f; clockGlitchT = 0.6f; sfx.Static(); return; }
        }
    }

    // ------------------------------------------------------------------ MIDNIGHT
    void StartMidnight()
    {
        int total = stats[0] + stats[1] + stats[2];
        int max = Mathf.Max(stats[0], Mathf.Max(stats[1], stats[2]));
        int min = Mathf.Min(stats[0], Mathf.Min(stats[1], stats[2]));
        if (total < 3) ending = 4;
        else if (max - min <= Mathf.Max(1, Mathf.RoundToInt(total * 0.15f))) ending = 3;
        else if (stats[0] == max) ending = 0;
        else if (stats[1] == max) ending = 1;
        else ending = 2;

        busy = -1; stareT = 0; msgT = 0; petSaysT = 0; lightsOutT = 0;
        staticT = 0.9f; sfx.Static();
        Go(Phase.Midnight);
    }

    void UpdateMidnight(int press)
    {
        float t = phaseT;
        if (t > 0.6f && !midnightSwitched)
        {
            midnightSwitched = true;
            dev.bgMat.mainTexture = worldNight;
            dev.shellMat.SetColor("_Color", new Color(0.85f, 0.3f, 0.6f, 0.45f));
            grain.amount = 0.08f;
            grain.tint = new Color(1f, 0.92f, 1f);
            sfx.Reveal();
        }

        if (ending == 4) { DrawHiddenEnding(t); }
        else
        {
            DrawLace(scr, 0);
            if (t < 0.6f) DrawRoom(1f, false);
            if (t < 1.0f) scr.TextBox("00:00", W / 2, 6, Art.HotPink, Art.Black, 2);

            if (t >= 0.6f && t < 2.6f)
            {
                // flicker between the kitten and what it really is, faster and faster
                float rate = Mathf.Lerp(3f, 20f, (t - 0.6f) / 2f);
                bool showForm = ((int)(t * rate)) % 2 == 1;
                if (showForm) DrawForm(Endings[ending].sprite, 0);
                else DrawPet(pet.stare, 0);
            }
            else if (t >= 2.6f)
            {
                if (!revealed) { revealed = true; sfx.Jingle(); flickerT = 0.1f; }
                int lift = 0;
                if (ending == 1 && t > 4.2f) lift = (int)((t - 4.2f) * 40f); // imp flies away
                DrawForm(Endings[ending].sprite, lift);
                TypeLine(Endings[ending].line, t - 2.8f, 8);
            }
        }

        if (t > 7.0f || (t > 3.5f && press >= 0)) FinishRun();
    }

    void DrawHiddenEnding(float t)
    {
        scr.Clear(Art.Black);
        if (t > 1.0f)
        {
            float open = Mathf.Clamp01((t - 1.0f) / 1.4f);
            scr.Ellipse(W / 2, 40, 34, 16 * open, Art.White);
            if (open > 0.3f)
            {
                int look = (int)(Mathf.Sin(t * 1.5f) * 6);
                scr.Ellipse(W / 2 + look, 40, 11 * open, 11 * open, Art.HotPink);
                scr.Ellipse(W / 2 + look, 40, 7 * open, 7 * open, Art.Black);
                scr.Rect(W / 2 + look - 4, 35, 2, 2, Art.White);
            }
        }
        if (t > 2.6f) TypeLine(Endings[4].line, t - 2.6f, 66);
    }

    void TypeLine(string line, float t, int y)
    {
        int n = Mathf.Clamp((int)(t * 14f), 0, line.Length);
        if (n <= 0) return;
        string wrapped = PixelCanvas.Wrap(line.Substring(0, n), 20);
        scr.TextCenter(wrapped, W / 2, y, Art.White, 1, Art.Black);
    }

    void FinishRun()
    {
        bool isNew = PlayerPrefs.GetInt("HP_end_" + ending, 0) == 0;
        PlayerPrefs.SetInt("HP_end_" + ending, 1);
        UpdateGhosts();
        PlayerPrefs.Save();
        newUnlock = isNew;
        Go(Phase.Ending);
    }
    bool newUnlock;

    // ------------------------------------------------------------------ ENDING CARD
    void UpdateEnding(int press)
    {
        DrawLace(scr, Time.time * 4f);
        var e = Endings[ending];
        int sw = PixelCanvas.SpriteW(e.sprite);
        int scale = 2;
        int bob = (int)(Mathf.Sin(Time.time * 2.5f) * 2);
        scr.Sprite(e.sprite, W / 2 - sw * scale / 2, 10 + bob, scale);

        scr.TextBox(e.name, W / 2, 46, Art.Yellow, Art.Black);
        scr.TextCenter(PixelCanvas.Wrap(e.line, 22), W / 2, 55, Art.White, 1, Art.Black);

        // ending slots
        int found = UnlockedCount();
        int sx = W / 2 - (TotalEndings * 10) / 2;
        for (int i = 0; i < TotalEndings; i++)
        {
            bool got = PlayerPrefs.GetInt("HP_end_" + i, 0) == 1;
            scr.Rect(sx + i * 10, 70, 8, 8, i == ending ? Art.HotPink : got ? Art.Pink : Art.DarkPurple);
            if (!got) scr.Text("?", sx + i * 10 + 3, 71, Art.Lavender);
        }
        // every 2 seconds, swap the ending count for a hint about an ending you haven't found yet
        string hint = LockedHint();
        bool showHint = hint != null && phaseT > 2.5f && ((int)(phaseT / 2f)) % 2 == 1;
        if (showHint) scr.TextBox(hint, W / 2, 80, Art.Yellow, Art.Black);
        else if (ghostNote != null && phaseT < 2.5f) scr.TextBox(ghostNote, W / 2, 80, Art.Lavender, Art.Black);
        else scr.TextBox((newUnlock ? "NEW! " : "") + "ENDING " + found + "/" + TotalEndings, W / 2, 80, Art.White, Art.Black);
        if (phaseT > 1.2f && (int)(Time.time * 2) % 2 == 0) scr.TextBox("ONE MORE TRY?", W / 2, 89, Art.Yellow, Art.HotPink);
        if (phaseT > 1.2f && press >= 0) StartHatch();
    }

    // one hint per ending (same order as Endings): what you did most during the evening
    static readonly string[] EndingHints = {
        "HINT: FEED A LOT", "HINT: PLAY A LOT", "HINT: SLEEP A LOT", "HINT: A BIT OF ALL", "HINT: DO NOTHING...",
    };

    // a hint for an ending not found yet (they take turns), or null if you found them all
    string LockedHint()
    {
        var locked = new System.Collections.Generic.List<int>();
        for (int i = 0; i < TotalEndings; i++) if (PlayerPrefs.GetInt("HP_end_" + i, 0) == 0) locked.Add(i);
        if (locked.Count == 0) return null;
        return EndingHints[locked[(int)(Time.time / 4f) % locked.Count]];
    }

    int UnlockedCount()
    {
        int n = 0;
        for (int i = 0; i < TotalEndings; i++) n += PlayerPrefs.GetInt("HP_end_" + i, 0);
        return n;
    }

    // ------------------------------------------------------------------ DRAW HELPERS
    void DrawPet(string[] frame, int jump, bool flip = false)
    {
        scr.Sprite(frame, (int)petX, FloorY - 32 - jump, 2, flip);
    }

    void DrawForm(string[] sprite, int lift)
    {
        int sw = PixelCanvas.SpriteW(sprite);
        int scale = sw > 16 ? 2 : 3;
        if (sw > 20) scale = 2;
        int x = W / 2 - sw * scale / 2;
        int y = 54 - sprite.Length * scale / 2 - lift;
        int bob = (int)(Mathf.Sin(Time.time * 3f) * 2);
        scr.Sprite(sprite, x, y + bob, scale);
    }

    void DrawClock(float p)
    {
        int mins = 18 * 60 + (int)(p * 359);
        string s = clockGlitchT > 0 ? (Random.value < 0.5f ? "??:??" : "00:00") : (mins / 60).ToString("00") + ":" + (mins % 60).ToString("00");
        scr.Rect(1, 1, 22, 9, Art.DarkPurple);
        scr.Text(s, 3, 3, p > 0.8f ? Art.HotPink : Art.White);
        // time left until midnight
        scr.Rect(25, 1, 70, 9, Art.DarkPurple);
        scr.Rect(27, 4, 50, 3, Art.Outline);
        scr.Rect(27, 4, (int)(50 * (1f - p)), 3, p > 0.8f ? Art.HotPink : Art.Pink);
        scr.Text("12AM", 79, 3, Art.Yellow);
    }

    void DrawButtonIcons()
    {
        string[] words = { "FEED", "PLAY", "SLEEP" };
        int[] cx = { 15, 48, 81 };
        scr.Rect(0, 86, W, 10, Art.DarkPurple);
        int most = Mathf.Max(stats[0], Mathf.Max(stats[1], stats[2]));
        for (int i = 0; i < 3; i++)
        {
            bool on = btnPress[i] > 0 || busy == i;
            int w = PixelCanvas.TextW(words[i]) + 4;
            scr.Rect(cx[i] - w / 2, 87, w, 7, on ? Art.HotPink : Art.Purple);
            scr.TextCenter(words[i], cx[i], 88, Art.White);
            // how many times you did it: a little bar under the word (the biggest one is yellow)
            int bw = Mathf.Min(30, stats[i] * 3);
            if (bw > 0) scr.Rect(cx[i] - bw / 2, 94, bw, 2, stats[i] == most ? Art.Yellow : Art.Lavender);
        }
    }

    // The pastel room. p = 0 (sunset) .. 1 (deep night)
    void DrawRoom(float p, bool ghostInWindow)
    {
        Color32 wallA = new Color32(201, 179, 238, 255), wallB = new Color32(216, 198, 245, 255);
        Color32[] floor = { new Color32(255, 192, 224, 255), new Color32(217, 194, 247, 255), new Color32(191, 240, 224, 255), new Color32(255, 241, 168, 255) };
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color32 c;
                if (y < FloorY - 26) c = ((x / 6) % 2 == 0) ? wallA : wallB;
                else c = floor[((x + y) / 6) % 4];
                scr.Set(x, y, c);
            }
        int floorTop = FloorY - 26;
        scr.Rect(0, floorTop, W, 1, Art.Outline);
        // bunting hearts
        for (int x = 2; x < W; x += 12) scr.Sprite(Art.Heart, x, 12, 1);
        // window
        int wx = 30, wy = 14, ww = 36, wh = 30;
        Color top = Color.Lerp(new Color(1f, 0.62f, 0.71f), new Color(0.11f, 0.1f, 0.29f), p);
        Color bot = Color.Lerp(new Color(1f, 0.82f, 0.54f), new Color(0.23f, 0.18f, 0.48f), p);
        for (int y = 0; y < wh; y++)
            for (int x = 0; x < ww; x++)
                scr.Set(wx + x, wy + y, Color.Lerp(top, bot, y / (float)wh));
        if (p > 0.3f)
        {
            int[] stars = { 3, 4, 12, 9, 25, 3, 30, 14, 8, 20, 20, 22, 16, 6 };
            for (int i = 0; i < stars.Length; i += 2)
                if ((int)(Time.time * 2 + i) % 5 != 0) scr.Blend(wx + stars[i], wy + stars[i + 1], Art.Yellow, Mathf.Clamp01((p - 0.3f) * 2f));
        }
        if (p > 0.15f) scr.Ellipse(wx + 27, wy + 8, 3, 3, Color.Lerp(new Color(1f, 0.9f, 0.6f), new Color(1f, 0.98f, 0.9f), p));
        if (ghostInWindow)
        {
            scr.Sprite(pet.idle, wx + 10, wy + 12, 1, false, 1f, new Color32(10, 6, 16, 255));
            scr.Rect(wx + 13, wy + 19, 1, 1, Art.White);
            scr.Rect(wx + 21, wy + 19, 1, 1, Art.White);
        }
        // frame + bars
        scr.Rect(wx - 2, wy - 2, ww + 4, 2, Art.Yellow); scr.Rect(wx - 2, wy + wh, ww + 4, 2, Art.Yellow);
        scr.Rect(wx - 2, wy, 2, wh, Art.Yellow); scr.Rect(wx + ww, wy, 2, wh, Art.Yellow);
        scr.Rect(wx + ww / 2 - 1, wy, 2, wh, Art.Yellow); scr.Rect(wx, wy + wh / 2 - 1, ww, 2, Art.Yellow);
        // curtains
        for (int y = wy - 4; y < wy + wh + 4; y++)
        {
            int sway = (int)(Mathf.Sin(Time.time * 1.2f + y * 0.2f) * (p > 0.6f ? 1.5f : 0.5f));
            for (int x = 0; x < 6; x++)
            {
                Color32 c = (x % 3 == 0) ? Art.HotPink : Art.Pink;
                scr.Set(wx - 8 + x + sway, y, c);
                scr.Set(wx + ww + 2 + x + sway, y, c);
            }
        }
        // rug
        scr.Ellipse(W / 2, FloorY + 1, 30, 5, Art.Yellow);
        scr.Ellipse(W / 2 + 8, FloorY + 1, 12, 3, Art.Pink);

        // night falls over the whole room
        scr.Darken(new Color32(30, 16, 60, 255), p * 0.38f);

        if (Application.isPlaying) DrawGhosts(p);
    }

    // ------------------------------------------------------------------ GHOST MEMORY
    void LoadGhosts()
    {
        ghostCount = Mathf.Clamp(PlayerPrefs.GetInt("HP_ghosts", 0), 0, MaxGhosts);
        for (int i = 0; i < MaxGhosts; i++)
            ghostPets[i] = Mathf.Clamp(PlayerPrefs.GetInt("HP_ghost_" + i, 0), 0, Animals.All.Length - 1);
    }

    // Called once at the end of a run. Neglected pet -> one more ghost. Cared-for pet -> one ghost can rest.
    void UpdateGhosts()
    {
        int total = stats[0] + stats[1] + stats[2];
        ghostNote = null;
        if (total < NeglectBelow)
        {
            if (ghostCount < MaxGhosts) { ghostPets[ghostCount] = petIndex; ghostCount++; }
            else { ghostPets[0] = ghostPets[1]; ghostPets[1] = ghostPets[2]; ghostPets[2] = petIndex; }
            ghostNote = "IT WILL REMEMBER";
        }
        else if (ghostCount > 0)
        {
            ghostCount--;
            ghostNote = "ONE CAN REST NOW";
        }
        PlayerPrefs.SetInt("HP_ghosts", ghostCount);
        for (int i = 0; i < MaxGhosts; i++) PlayerPrefs.SetInt("HP_ghost_" + i, ghostPets[i]);
    }

    // Faint, see-through pets from earlier runs, floating in the corners of the room.
    void DrawGhosts(float p)
    {
        int[,] spots = { { 76, 24 }, { 3, 26 }, { 78, 44 } };
        for (int i = 0; i < ghostCount; i++)
        {
            float t = Time.time + i * 1.7f;
            // they fade in and out, and get clearer as midnight comes (and when your pet stares)
            float a = Mathf.Lerp(0.3f, 0.55f, p) * (0.7f + 0.3f * Mathf.Sin(t * 1.3f));
            if (stareT > 0) a = 0.75f;
            if ((int)(t * 7f) % 23 == 0) continue;       // tiny flicker
            int bob = (int)(Mathf.Sin(t * 1.1f) * 2f);
            var g = Animals.All[ghostPets[i]];
            bool closed = (int)(t * 0.5f) % 4 == 0;
            scr.Sprite(closed ? g.blink : g.idle, spots[i, 0], spots[i, 1] + bob, 1, i % 2 == 1, a);   // its own colours, see-through
        }
    }

    // Black background with pink lace: scallops, net and spiral roses.
    static void DrawLace(PixelCanvas c, float scroll)
    {
        int W = c.W, H = c.H;
        Color32 bg = new Color32(13, 7, 16, 255);
        int off = (int)scroll;
        float[,] roses = { { 0.25f, 0.45f }, { 0.75f, 0.3f }, { 0.6f, 0.8f }, { 0.1f, 0.9f }, { 0.95f, 0.7f } };
        float rr = Mathf.Max(8f, W * 0.11f);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color32 col = bg;
                int sy = y + off;
                if (((x + sy) % 4 == 0) && ((x - sy + 4000) % 4 == 0)) col = Art.LaceDim;
                // roses
                for (int r = 0; r < roses.GetLength(0); r++)
                {
                    float cx = roses[r, 0] * W, cy = (roses[r, 1] * H - off) % H; if (cy < 0) cy += H;
                    float dx = x - cx, dy = y - cy, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < rr)
                    {
                        float a = Mathf.Atan2(dy, dx) / (2 * Mathf.PI);
                        float spiral = Mathf.Repeat((d + a * 3f) / 3f, 1f);
                        col = spiral < 0.45f ? Art.Pink : bg;
                    }
                    else if (d < rr + 2) col = Art.LaceDim;
                }
                // scallop border top and bottom
                int band = Mathf.Max(6, H / 12);
                int sx = x % (band * 2) - band;
                if (y < band && sx * sx + (y - band) * (y - band) <= band * band) col = ((x + y) % 3 == 0) ? bg : Art.Pink;
                int by = H - 1 - y;
                if (by < band && sx * sx + (by - band) * (by - band) <= band * band) col = ((x + y) % 3 == 0) ? bg : Art.Pink;
                c.Set(x, y, col);
            }
    }

    // Big background behind the device.
    Texture2D BuildWorld(bool night)
    {
        var c = new PixelCanvas(320, 180);
        if (night) DrawLace(c, 0);
        else
        {
            Color top = new Color(0.42f, 0.25f, 0.85f), mid = new Color(0.82f, 0.4f, 0.85f), bot = new Color(0.55f, 0.45f, 0.95f);
            for (int y = 0; y < c.H; y++)
            {
                float t = y / (float)c.H;
                Color col = t < 0.5f ? Color.Lerp(top, mid, t * 2) : Color.Lerp(mid, bot, (t - 0.5f) * 2);
                for (int x = 0; x < c.W; x++)
                {
                    // ordered dither between bands for a pixel look
                    float d = ((x + y) % 2 == 0) ? 0.015f : -0.015f;
                    c.Set(x, y, new Color(col.r + d, col.g + d, col.b + d));
                }
            }
            // clouds
            var rng = new System.Random(3);
            Color32 cloud = new Color32(216, 210, 242, 255), cloudShade = new Color32(181, 168, 230, 255), moon = new Color32(255, 240, 180, 255);
            int[,] clouds = { { 40, 40 }, { 250, 30 }, { 70, 140 }, { 280, 130 }, { 170, 95 } };
            for (int i = 0; i < clouds.GetLength(0); i++)
            {
                int cx = clouds[i, 0], cy = clouds[i, 1];
                for (int k = 0; k < 5; k++)
                {
                    int ox = cx + (k - 2) * 9, oy = cy + ((k % 2 == 0) ? 0 : -5);
                    c.Ellipse(ox, oy + 2, 9, 6, cloudShade);
                    c.Ellipse(ox, oy, 9, 6, cloud);
                }
                // little swirl
                c.Ellipse(cx - 6, cy - 4, 3, 3, moon);
                c.Ellipse(cx - 5, cy - 5, 2, 2, cloud);
            }
            // stars
            for (int i = 0; i < 90; i++)
            {
                int x = rng.Next(c.W), y = rng.Next(c.H);
                Color32 s = (i % 3 == 0) ? Art.Yellow : (i % 3 == 1) ? Art.White : Art.LightPink;
                c.Set(x, y, s);
                if (i % 5 == 0) { c.Set(x - 1, y, s); c.Set(x + 1, y, s); c.Set(x, y - 1, s); c.Set(x, y + 1, s); }
            }
        }
        // hint text
        string hint = "A: FEED   S: PLAY   D: SLEEP   (OR CLICK THE PINK BUTTONS)";
        c.TextCenter(hint, c.W / 2, c.H - 12, night ? Art.Pink : Art.White, 1, Art.DarkPurple);
        c.Upload();
        return c.Tex;
    }
}
