using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        SpriteRenderer arrivalLeaves, arrivalLight;
        float arrivalTime;

        void BuildRenacerArrival()
        {
            arrivalLeaves = arrivalLight = null;
            arrivalTime = 0;
            if (!FoundryExpeditionReview.RenacerOpeningSelected || host.Session.State.Temporary.Space != StableIds.Bank) return;

            floorSurface.sprite = Asset(ExpeditionPaint(StableIds.Bank, "patio", RenacerPrologue.Art+"patio-paving"));
            Fit(floorSurface,new V(19,9));
            Image("Trama · lomas y tejados al fondo",RenacerPrologue.Art+"patio-distance",new V(.1f,5.5f),new V(27,5.2f),-18);
            Image("Trama · jardín junto al muro",RenacerPrologue.Art+"patio-bank",new V(6.1f,3.49f),new V(4.4f,1.7f),7);
            if (HasExpeditionPaint(StableIds.Bank))
            {
                // Registro de la junta local respecto al ancho de referencia de Patio.
                const float unitsPerPixel = 10.1f / 640f;
                Image("Patio · junta del Paso de servicio", ExpeditionArt + "patio-paso-norte",
                    new V(371f * unitsPerPixel, 229f * unitsPerPixel),
                    new V(216f * unitsPerPixel, 136f * unitsPerPixel), 8);
            }
            Image("Trama · arcada en primer plano",RenacerPrologue.Art+"patio-eave",new V(-5.5f,-4.57f),new V(8.7f,1.75f),19);
            arrivalLeaves = Image("Trama · hojas sobre la arcada",RenacerPrologue.Art+"patio-leaves",new V(6.15f,-4.40f),new V(7.0f,1.6f),19);
            arrivalLight = Image("Trama · luz sobre la piedra", "NoSpark/Renacimiento/Art/Menu/spark_glow",new V(1.7f,1.8f),new V(10,4),2);
        }

        void TickRenacerArrival(float dt)
        {
            if (!arrivalLeaves) return;
            arrivalTime += dt;
            float sway = ReviewProfiles.ReducedMotion ? 0 : Mathf.Sin(arrivalTime*1.1f);
            arrivalLeaves.transform.localRotation = Quaternion.Euler(0,0,sway*1.7f);
            arrivalLight.color = new Color(1f,.81f,.48f,.20f+sway*.035f);
        }
    }
}
