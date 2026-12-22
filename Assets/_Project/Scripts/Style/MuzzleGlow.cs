using UnityEngine;

namespace LastResort.Style
{
    /// <summary>
    /// Leva os dois clarões do aviso do tiro do chefão 1 até a boca dos lançadores do modelo. No molde cinza eles são fixos ao lado do corpo;
    /// com os antebraços erguidos à frente do peito, ficariam soltos no ar. Só visual: de onde os projéteis nascem não muda.
    /// </summary>
    [DefaultExecutionOrder(210)] // depois da animação do quadro
    public sealed class MuzzleGlow : MonoBehaviour
    {
        const string RightLight = "Aviso Rajada/Luz D", LeftLight = "Aviso Rajada/Luz E";
        /// <summary>Tamanho do clarão, em metros: cobre os quatro canos sem engolir o antebraço.</summary>
        const float Size = 0.2f;

        [Tooltip("Ossos dos antebraços, direito e esquerdo.")]
        [SerializeField] private Transform[] arms;
        [Tooltip("Boca de cada lançador, no espaço do osso (medida na montagem).")]
        [SerializeField] private Vector3[] mouths;

        Transform right, left;

        public void Set(Transform[] bones, Vector3[] localMouths)
        {
            arms = bones;
            mouths = localMouths;
        }

        public Vector3 Mouth(int side) => arms[side].TransformPoint(mouths[side]);

        void Start()
        {
            right = Find(RightLight);
            left = Find(LeftLight);
        }

        Transform Find(string path)
        {
            var found = transform.parent != null ? transform.parent.Find(path) : null;
            if (found != null) found.localScale = Vector3.one * Size;
            return found;
        }

        void LateUpdate()
        {
            if (transform.parent == null) return; // morto: o corpo já se soltou
            if (right != null) right.position = Mouth(0);
            if (left != null) left.position = Mouth(1);
        }
    }
}
