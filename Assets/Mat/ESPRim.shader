Shader "Custom/ESPRim"
{
    Properties
    {
        _RimColor ("Rim Color", Color) = (0,1,0,1) // Çizgi Rengi (Yeşil)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 3.0 // Çizgi İnceliği
    }
    SubShader
    {
        // "Queue"="Transparent" -> Şeffaf olması için
        // "IgnoreProjector"="True" -> Işıklardan etkilenmesin
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        
        // --- ESP HİLESİ ---
        ZTest Always // Duvarın arkasından her zaman görün!
        ZWrite Off   // Derinlik yazma (Diğer objeleri bozma)
        Blend SrcAlpha One // Parlaklık ekle (Additive Blend)

        CGPROGRAM
        #pragma surface surf Lambert alpha:fade

        struct Input
        {
            float3 viewDir; // Kameranın baktığı yön
        };

        float4 _RimColor;
        float _RimPower;

        void surf (Input IN, inout SurfaceOutput o)
        {
            // --- MATEMATİKSEL SİHİR ---
            // Kameranın açısı ile objenin yüzey açısını kıyasla (Dot Product).
            // Kenarlar 1'e yakın, orta 0'a yakın çıkar.
            half rim = 1.0 - saturate(dot (normalize(IN.viewDir), o.Normal));
            
            // Rengi ata (Kenarları parlat)
            o.Emission = _RimColor.rgb * pow (rim, _RimPower);
            
            // Ortayı şeffaf yap (Alpha)
            // Rim gücüne göre şeffaflığı ayarla. Orta kısım görünmez olur.
            o.Alpha = pow (rim, _RimPower);
        }
        ENDCG
    }
    FallBack "Diffuse"
}