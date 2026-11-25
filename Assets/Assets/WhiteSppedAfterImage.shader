Shader "Custom/WhiteSpeedAfterimage"
{
    Properties
    {
        [PerRendererData]
        _MainTex(
            "Sprite Texture",
            2D
        ) = "white" {}

        _Color(
            "Tint",
            Color
        ) = (1,1,1,1)

        _CutProgress(
            "Cut Progress",
            Range(0,1)
        ) = 0

        _StripeCount(
            "Stripe Count",
            Float
        ) = 10

        _LineThickness(
            "Line Thickness",
            Range(0.01,0.45)
        ) = 0.08

        _GhostAlpha(
            "Ghost Alpha",
            Range(0,1)
        ) = 1
    }


    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }


        Cull Off
        Lighting Off
        ZWrite Off


        Blend One OneMinusSrcAlpha


        Pass
        {
            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"


            struct appdata
            {
                float4 vertex : POSITION;

                float4 color : COLOR;

                float2 texcoord : TEXCOORD0;
            };


            struct v2f
            {
                float4 vertex : SV_POSITION;

                fixed4 color : COLOR;

                float2 texcoord : TEXCOORD0;
            };


            sampler2D _MainTex;

            fixed4 _Color;

            float _CutProgress;

            float _StripeCount;

            float _LineThickness;

            float _GhostAlpha;


            v2f vert(
                appdata input
            )
            {
                v2f output;


                output.vertex =
                    UnityObjectToClipPos(
                        input.vertex
                    );


                output.texcoord =
                    input.texcoord;


                output.color =
                    input.color *
                    _Color;


                return output;
            }


            float RandomRow(
                float value
            )
            {
                return frac(
                    sin(
                        value *
                        12.9898 +
                        78.233
                    )
                    *
                    43758.5453
                );
            }


            fixed4 frag(
                v2f input
            ) : SV_Target
            {
                fixed4 textureColor =
                    tex2D(
                        _MainTex,
                        input.texcoord
                    );


                // =========================================
                // HORIZONTAL ROW
                // =========================================

                float scaledY =
                    input.texcoord.y *
                    _StripeCount;


                float row =
                    floor(
                        scaledY
                    );


                float localY =
                    frac(
                        scaledY
                    );


                // =========================================
                // RANDOM CUT ORDER
                // =========================================

                float randomValue =
                    RandomRow(
                        row
                    );


                float rowCutProgress =
                    saturate(
                        (
                            _CutProgress -
                            randomValue *
                            0.55
                        )
                        /
                        0.45
                    );


                // =========================================
                // HORIZONTAL LINE
                // =========================================

                float distanceFromCenter =
                    abs(
                        localY -
                        0.5
                    );


                float lineMask =
                    1.0 -
                    step(
                        _LineThickness,
                        distanceFromCenter
                    );


                /*
                 * Au début :
                 * silhouette entière.
                 *
                 * Puis chaque bande horizontale
                 * est progressivement réduite
                 * à un trait.
                 */
                float cutMask =
                    lerp(
                        1.0,
                        lineMask,
                        rowCutProgress
                    );


                // =========================================
                // FINAL ALPHA
                // =========================================

                float alpha =
                    textureColor.a *
                    input.color.a *
                    _GhostAlpha *
                    cutMask;


                /*
                 * RGB complètement blanc.
                 *
                 * On utilise uniquement l'alpha
                 * du sprite original.
                 */
                fixed3 finalColor =
                    fixed3(
                        1.0,
                        1.0,
                        1.0
                    );


                /*
                 * Premultiplied alpha.
                 */
                return fixed4(
                    finalColor * alpha,
                    alpha
                );
            }

            ENDCG
        }
    }
}