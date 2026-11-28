using UnityEngine;

namespace MotionArcade.Core
{
    // מצלמה לסרטון (גיא, 2026-11-24, צילום קליפים ל-GitHub): מה שמופיע במסך המחשב, לא בקסדה.
    // התמונה של הקסדה זזה עם כל תנועה קטנה של הראש, ועין אחת רואה פחות לצד של האף, אז הצדדים נחתכים.
    // המצלמה הזו רחבה יותר, עוקבת אחרי הראש ברכות ומחליקה את הרעידות. אותו רעיון כמו ב-The Lab.
    // - הזמן הוא unscaled: תפריט ה-Pause עוצר את timeScale, והמצלמה צריכה להמשיך לעקוב אחרי הראש.
    // - הכדור השחור של ScreenFader (רדיוס 25 ס"מ סביב הראש) נשאר סביב המצלמה, כי היא מפגרת רק כמה ס"מ.
    // - בלי תג MainCamera ובלי AudioListener: Camera.main (הלוחות שפונים לראש) והשמע נשארים של הקסדה.
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(1000)]   // אחרי המעקב של הראש ואחרי BodyCollision
    public class SpectatorCamera : MonoBehaviour
    {
        [SerializeField] private Transform head;                  // המצלמה של הקסדה
        [SerializeField] private float horizontalFov = 90f;       // רוחב שדה הראייה בסרטון, במעלות
        [SerializeField] private float positionSmoothTime = 0.08f;
        [SerializeField] private float rotationSharpness = 7f;    // כמה מהר הסיבוב משיג את הראש. גבוה = פחות החלקה
        [SerializeField] private bool levelHorizon = true;        // הטיה של הראש לצד לא מטה את כל הסרטון
        [SerializeField] private float snapDistance = 1f;         // קפיצה גדולה מזה (טלפורט, כניסה לאולם) לא מוחלקת
        // "בהוקי האוויר המצלמה לא קלטה את היד שמחזיקה את המחבט" (גיא, 2026-11-28): הידיים מתחת לקו המבט.
        // מוריד את המסגרת (lens shift) בחלק מחצי הגובה: רואים יותר למטה ופחות תקרה, באותו זום ובלי להטות את התמונה
        [SerializeField, Range(0f, 0.6f)] private float frameLower = 0.25f;

        private Camera cam;
        private Vector3 velocity;

        public Transform Head => head;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            // מצייר רק למסך המחשב, לא לקסדה. ב-URP מה שקובע זה allowXRRendering (stereoTargetEye לבד לא מספיק):
            // כשזה נשאר דלוק, המצלמה המוחלקת צוירה לתוך הקסדה מעל התמונה האמיתית, וגיא קיבל סחרחורת (2026-11-24),
            // והחלון במחשב הראה את המראה הרגילה של הקסדה (עין אחת, חתוכה)
            cam.stereoTargetEye = StereoTargetEyeMask.None;
            if (TryGetComponent(out UnityEngine.Rendering.Universal.UniversalAdditionalCameraData data)) data.allowXRRendering = false;
            if (head == null && Camera.main != null) head = Camera.main.transform;
        }

        private void OnEnable() => Snap();

        private void OnDisable()
        {
            if (cam != null) cam.ResetProjectionMatrix();
        }

        // פרספקטיבה רגילה ברוחב horizontalFov, אבל המרכז של התמונה מעל קו המבט: lower = כמה מחצי הגובה עובר מלמעלה למטה
        public static Matrix4x4 Projection(float horizontalFov, float aspect, float lower, float near, float far)
        {
            float tanH = Mathf.Tan(horizontalFov * 0.5f * Mathf.Deg2Rad);
            float tanV = tanH / aspect;
            float shift = tanV * lower;
            return Matrix4x4.Frustum(-tanH * near, tanH * near, (-tanV - shift) * near, (tanV - shift) * near, near, far);
        }

        private void LateUpdate()
        {
            if (head == null) return;

            // Unity מגדיר זווית ראייה אנכית. מחשבים אותה מהרוחב שרוצים ומהיחס של המסך (חלון בגודל אחר = אותו רוחב)
            cam.fieldOfView = Camera.HorizontalToVerticalFieldOfView(horizontalFov, cam.aspect);
            cam.projectionMatrix = Projection(horizontalFov, cam.aspect, frameLower, cam.nearClipPlane, cam.farClipPlane);

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f || (head.position - transform.position).sqrMagnitude > snapDistance * snapDistance)
            {
                Snap();
                return;
            }

            transform.position = Vector3.SmoothDamp(transform.position, head.position, ref velocity, positionSmoothTime, Mathf.Infinity, dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, Target(), Follow(rotationSharpness, dt));
        }

        // 1 פחות Exp: אותה החלקה בכל קצב פריימים, 60, 90 או 120
        public static float Follow(float sharpness, float dt) => 1f - Mathf.Exp(-sharpness * dt);

        // אותו כיוון מבט, אבל "למעלה" תמיד למעלה (בלי roll). במבט כמעט ישר למעלה או למטה אין אופק ליישר
        public static Quaternion Level(Quaternion rotation)
        {
            Vector3 forward = rotation * Vector3.forward;
            if (Mathf.Abs(Vector3.Dot(forward, Vector3.up)) > 0.99f) return rotation;
            return Quaternion.LookRotation(forward, Vector3.up);
        }

        private Quaternion Target() => levelHorizon ? Level(head.rotation) : head.rotation;

        private void Snap()
        {
            if (head == null) return;
            transform.SetPositionAndRotation(head.position, Target());
            velocity = Vector3.zero;
        }
    }
}
