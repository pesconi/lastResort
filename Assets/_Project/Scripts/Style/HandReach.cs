using UnityEngine;

namespace LastResort.Style
{
    /// <summary>
    /// Leva a mão direita a um ponto por cima do que o corpo já faz: inclina o tronco e dobra o braço, sem clipe e sem tocar nas pernas,
    /// então a corrida segue igual. Usa só os ossos humanoides: vale para qualquer modelo com o mesmo esqueleto. Chamar no LateUpdate.
    /// </summary>
    public sealed class HandReach
    {
        sealed class Joint
        {
            public Transform bone;
            Quaternion before, written;
            bool touched;

            /// <summary>Se a animação não regravou o osso neste quadro, volta ao que ela tinha deixado: o gesto nunca se acumula.</summary>
            public void Begin()
            {
                if (touched && bone.localRotation == written) bone.localRotation = before;
                before = bone.localRotation;
            }

            public void End(float weight)
            {
                bone.localRotation = written = Quaternion.Slerp(before, bone.localRotation, weight);
                touched = true;
            }
        }

        const float FullStretch = 0.97f;

        readonly Joint spine, upper, fore;
        readonly Transform hand;

        public HandReach(Animator animator)
        {
            spine = new Joint { bone = animator.GetBoneTransform(HumanBodyBones.Spine) };
            upper = new Joint { bone = animator.GetBoneTransform(HumanBodyBones.RightUpperArm) };
            fore = new Joint { bone = animator.GetBoneTransform(HumanBodyBones.RightLowerArm) };
            hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        }

        public Transform Hand => hand;
        public Vector3 Elbow => fore.bone.position;
        public Vector3 Shoulder => upper.bone.position;

        /// <param name="lean">Quanto o tronco se inclina para o lado do ponto (graus).</param>
        public void Apply(Vector3 target, float weight, float lean)
        {
            if (weight <= 0f) return;
            spine.Begin();
            Vector3 way = target - spine.bone.position;
            way.y = 0f;
            if (way.sqrMagnitude > 0.0001f) spine.bone.rotation = Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, way.normalized)) * spine.bone.rotation;
            spine.End(weight);

            upper.Begin();
            fore.Begin();
            Bend(target);
            upper.End(weight);
            fore.End(weight);
        }

        void Bend(Vector3 target)
        {
            Vector3 a = upper.bone.position, b = fore.bone.position, c = hand.position;
            float first = Vector3.Distance(a, b), second = Vector3.Distance(b, c);
            float reach = Mathf.Clamp(Vector3.Distance(a, target), Mathf.Abs(first - second) + 0.02f, (first + second) * FullStretch);
            float wanted = Mathf.Acos(Mathf.Clamp((first * first + second * second - reach * reach) / (2f * first * second), -1f, 1f)) * Mathf.Rad2Deg;
            Vector3 hinge = Vector3.Cross(a - b, c - b);
            if (hinge.sqrMagnitude < 1e-6f) hinge = Vector3.Cross(a - b, Vector3.up);
            fore.bone.rotation = Quaternion.AngleAxis(wanted - Vector3.Angle(a - b, c - b), hinge.normalized) * fore.bone.rotation;
            upper.bone.rotation = Quaternion.FromToRotation(hand.position - a, target - a) * upper.bone.rotation;
        }
    }
}
