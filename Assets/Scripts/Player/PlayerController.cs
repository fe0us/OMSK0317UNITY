using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public sealed class PlayerController : MonoBehaviour
{
    [SerializeField] private Transform view;
    [SerializeField, Min(0.1f)] private float walkSpeed = 2.8f;
    [SerializeField, Min(0.1f)] private float fastWalkSpeed = 4.4f;
    [SerializeField, Min(0.1f)] private float acceleration = 18f;
    [SerializeField, Min(0.01f)] private float mouseSensitivity = 2f;
    [SerializeField, Range(1f, 89f)] private float pitchLimit = 85f;

    [Header("Покачивание камеры")]
    [Tooltip("Вертикальная амплитуда шага в метрах. Ноль отключает покачивание.")]
    [SerializeField, Range(0f, .08f)] private float stepHeight = .032f;
    [Tooltip("Количество шагов в секунду при обычной ходьбе.")]
    [SerializeField, Range(1f, 3f)] private float stepsPerSecond = 1.8f;

    [Header("Шаги")]
    [SerializeField] private AudioClip[] tileSteps;
    [SerializeField] private AudioClip[] graniteSteps;
    [SerializeField] private AudioClip[] asphaltSteps;
    [SerializeField] private AudioClip grateRattle;
    [SerializeField, Range(0f, 1f)] private float stepVolume = .47f;

    public float Sensitivity { get => mouseSensitivity; set => mouseSensitivity = value; }
    public float StepHeight { get => stepHeight; set => stepHeight = value; }

    private Vector3 restingViewPosition;
    private float stridePhase;
    private float stepAmplitude;
    private CharacterController capsule;
    private Vector3 planarVelocity;
    private float verticalSpeed;
    private float pitch;
    private readonly System.Random stepRandom = new System.Random();
    private AudioSource footEmitter, grateEmitter;
    private float lastGrateContact = float.NegativeInfinity;
    private AudioClip previousStep;

    private void Awake()
    {
        capsule = GetComponent<CharacterController>();
        restingViewPosition = view.localPosition;
        if (tileSteps != null && tileSteps.Length > 0)
            footEmitter = MetroAudioEmitter.Create(transform, "Шаги игрока");
        if (grateRattle != null)
            grateEmitter = MetroAudioEmitter.Create(transform, "Дребезг решётки", .65f, 8f);
    }

    private void OnEnable()
    {
        SetCursor(true);
    }

    private void OnDisable()
    {
        planarVelocity = Vector3.zero;
        verticalSpeed = 0f;
        stepAmplitude = 0f;
        stridePhase = 0f;
        view.localPosition = restingViewPosition;
        SetCursor(false);
    }

    private static void SetCursor(bool captured)
    {
        Cursor.lockState = captured ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !captured;
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
            SetCursor(true);

        Vector2 movement = Vector2.zero;
        bool fastWalk = false;
        if (Cursor.lockState == CursorLockMode.Locked && Application.isFocused)
        {
            Look(new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")));
            movement = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            fastWalk = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        }
        Move(movement, fastWalk, Time.deltaTime);
    }

    public void TranslateForLoop(Vector3 offset)
    {
        capsule.enabled = false;
        transform.position += offset;
        capsule.enabled = true;
        Physics.SyncTransforms();
    }

    private void Look(Vector2 delta)
    {
        transform.Rotate(0f, delta.x * mouseSensitivity, 0f);
        pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, -pitchLimit, pitchLimit);
        view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void Move(Vector2 input, bool fastWalk, float deltaTime)
    {
        input = Vector2.ClampMagnitude(input, 1f);
        Vector3 direction = transform.right * input.x + transform.forward * input.y;
        float speed = fastWalk ? fastWalkSpeed : walkSpeed;
        planarVelocity = Vector3.MoveTowards(planarVelocity, direction * speed, acceleration * deltaTime);
        if (capsule.isGrounded && verticalSpeed < 0f)
            verticalSpeed = -2f;
        verticalSpeed += Physics.gravity.y * deltaTime;
        Vector3 before = transform.position;
        capsule.Move((planarVelocity + Vector3.up * verticalSpeed) * deltaTime);
        Vector3 displacement = transform.position - before;
        displacement.y = 0f;
        UpdateStepMotion(displacement.magnitude, deltaTime);
    }

    private void UpdateStepMotion(float distance, float deltaTime)
    {
        if (deltaTime <= 0f)
            return;

        float speedRatio = capsule.isGrounded ? distance / (deltaTime * walkSpeed) : 0f;
        float intensity = Mathf.Clamp(speedRatio, 0f, 1.4f);
        if (speedRatio > .04f)
        {
            // A stride covers two steps. Faster walking also lengthens each step.
            float cadence = stepsPerSecond * Mathf.Min(speedRatio, 1f)
                          * Mathf.Lerp(1f, 1.3f, Mathf.InverseLerp(walkSpeed, fastWalkSpeed, speedRatio * walkSpeed));
            float nextPhase = stridePhase + Mathf.PI * cadence * deltaTime;
            if (Mathf.FloorToInt(nextPhase / Mathf.PI) != Mathf.FloorToInt(stridePhase / Mathf.PI))
                PlayFootstep(intensity);
            stridePhase = Mathf.Repeat(nextPhase, 2f * Mathf.PI);
        }
        else
            intensity = 0f;

        float blend = 1f - Mathf.Exp(-10f * deltaTime);
        stepAmplitude = Mathf.Lerp(stepAmplitude, intensity, blend);
        if (stepAmplitude < .001f && intensity == 0f)
            stepAmplitude = 0f;

        // A short dip on footfall and a smaller lateral shift on alternating feet.
        float vertical = -.85f * Mathf.Cos(2f * stridePhase) - .15f * Mathf.Cos(4f * stridePhase);
        Vector3 offset = new Vector3(.28f * Mathf.Sin(stridePhase), vertical, 0f);
        view.localPosition = restingViewPosition + offset * (stepHeight * stepAmplitude);
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (grateEmitter == null || hit.collider == null || Mathf.Abs(hit.normal.y) > .4f ||
            Vector3.Dot(planarVelocity, hit.normal) > -.75f)
            return;

        Vector3 contact = hit.point;
        bool stationGrate = hit.collider.name == "COL_Props" &&
                            contact.x > 4.35f && contact.x < 4.65f &&
                            contact.z > -3.45f && contact.z < 1.85f;
        if (!stationGrate && hit.collider.name != "COL_Exit_C_Closed")
            return;

        bool newContact = Time.time - lastGrateContact > .50f;
        lastGrateContact = Time.time;
        if (!newContact)
            return;

        grateEmitter.transform.SetParent(hit.collider.transform, true);
        grateEmitter.transform.position = contact;
        grateEmitter.PlayOneShot(grateRattle, .34f);
    }

    private void PlayFootstep(float intensity)
    {
        if (footEmitter == null)
            return;

        // The street platforms sit above the granite stair flights.
        float height = transform.position.y;
        AudioClip[] clips = height > 2.54f ? asphaltSteps : height > .16f ? graniteSteps : tileSteps;
        if (clips == null || clips.Length == 0)
            clips = tileSteps;

        int index = stepRandom.Next(clips.Length);
        if (clips.Length > 1 && clips[index] == previousStep)
            index = (index + 1) % clips.Length;

        previousStep = clips[index];
        if (previousStep == null)
            return;

        footEmitter.pitch = .96f + .08f * (float)stepRandom.NextDouble()
                          + .035f * Mathf.Clamp01(intensity - 1f);
        float weight = Mathf.Lerp(.24f, 1f, Mathf.Clamp01(intensity));
        footEmitter.PlayOneShot(previousStep, stepVolume * weight);
    }
}
