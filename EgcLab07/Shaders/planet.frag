#version 330 core

// Tema 7, varianta C: planeta. Zgomot 3D (fbm) calculat din pozitia punctului pe sfera.

in vec3 vColor;       // griul umbririi (de la vertex shader)
in vec2 vUV;
in vec3 vLocalPos;    // pozitia in object space (pe sfera)

uniform bool uShowUV;
uniform float uTime;
uniform vec3 uSeed;           // samanta zgomotului (se schimba lin la planeta noua)
uniform float uSeaLevel;      // inaltimea sub care este ocean
uniform float uIceLatitude;   // latitudinea (sin) de la care incep calotele de gheata
uniform float uNoiseScale;    // marimea continentelor
uniform int uOctaves;         // numarul de straturi ale lui fbm
uniform float uCloudAmount;   // 0 = fara nori, 1 = nori (Tween)
uniform float uCloudSpeed;    // viteza norilor

out vec4 FragColor;

float hash(vec3 p)
{
    return fract(sin(dot(p, vec3(127.1, 311.7, 74.7))) * 43758.5453);
}

// Zgomot valoare 3D: 8 colturi, interpolare pe x, apoi pe y, apoi pe z.
float noise3(vec3 p)
{
    vec3 i = floor(p);
    vec3 f = fract(p);
    vec3 u = f * f * (3.0 - 2.0 * f);

    float c000 = hash(i);
    float c100 = hash(i + vec3(1.0, 0.0, 0.0));
    float c010 = hash(i + vec3(0.0, 1.0, 0.0));
    float c110 = hash(i + vec3(1.0, 1.0, 0.0));
    float c001 = hash(i + vec3(0.0, 0.0, 1.0));
    float c101 = hash(i + vec3(1.0, 0.0, 1.0));
    float c011 = hash(i + vec3(0.0, 1.0, 1.0));
    float c111 = hash(i + vec3(1.0, 1.0, 1.0));

    float x00 = mix(c000, c100, u.x);
    float x10 = mix(c010, c110, u.x);
    float x01 = mix(c001, c101, u.x);
    float x11 = mix(c011, c111, u.x);

    float y0 = mix(x00, x10, u.y);
    float y1 = mix(x01, x11, u.y);

    return mix(y0, y1, u.z);
}

// fbm normalizat in [0, 1]: uOctaves straturi, fiecare de doua ori mai fin si mai slab.
float fbm(vec3 p)
{
    float sum = 0.0;
    float amplitude = 0.5;
    float norm = 0.0;
    for (int i = 0; i < uOctaves; i++)
    {
        sum += amplitude * noise3(p);
        norm += amplitude;
        p = p * 2.0 + vec3(5.2, 1.3, 8.7);
        amplitude *= 0.5;
    }
    return sum / max(norm, 0.0001);
}

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    vec3 n = normalize(vLocalPos);

    // Inaltimea terenului la acest punct.
    float h = fbm(n * uNoiseScale + uSeed);

    // Latimile marginilor: aproximativ un pixel (fwidth), cu un minim pentru treceri line intre zone.
    float wc = max(fwidth(h), 0.003);
    float wl = max(fwidth(h), 0.012);

    // Ocean: mai deschis langa tarm, mai inchis in adancime.
    vec3 shallow = vec3(0.20, 0.62, 0.78);
    vec3 deep = vec3(0.02, 0.12, 0.38);
    vec3 ocean = mix(shallow, deep, smoothstep(0.0, 0.20, uSeaLevel - h));

    // Uscatul, pe inaltime: plaja, campie, padure, munte, zapada.
    vec3 beach = vec3(0.86, 0.80, 0.55);
    vec3 plain = vec3(0.45, 0.66, 0.25);
    vec3 forest = vec3(0.10, 0.38, 0.15);
    vec3 rock = vec3(0.45, 0.40, 0.36);
    vec3 snow = vec3(0.95, 0.96, 0.98);

    vec3 land = beach;
    land = mix(land, plain, smoothstep(uSeaLevel + 0.030 - wl, uSeaLevel + 0.030 + wl, h));
    land = mix(land, forest, smoothstep(uSeaLevel + 0.090 - wl, uSeaLevel + 0.090 + wl, h));
    land = mix(land, rock, smoothstep(uSeaLevel + 0.160 - wl, uSeaLevel + 0.160 + wl, h));
    land = mix(land, snow, smoothstep(uSeaLevel + 0.230 - wl, uSeaLevel + 0.230 + wl, h));

    vec3 color = mix(ocean, land, smoothstep(uSeaLevel - wc, uSeaLevel + wc, h));

    // Calotele de gheata: peste o latitudine data, cu margine neregulata (zgomot).
    float lat = abs(n.y);
    float edge = uIceLatitude + (noise3(n * 6.0 + uSeed.zxy) - 0.5) * 0.20;
    float wi = max(fwidth(lat), 0.004);
    float ice = smoothstep(edge - wi, edge + wi, lat);
    color = mix(color, vec3(0.93, 0.96, 1.0), ice);

    // Norii: un al doilea zgomot, care se misca in timp (independent de samanta).
    vec3 cp = n * uNoiseScale * 1.5
            + vec3(uTime * uCloudSpeed, 0.0, uTime * uCloudSpeed * 0.5)
            + vec3(31.7, 4.1, 17.3);
    float cloud = smoothstep(0.52, 0.68, fbm(cp)) * uCloudAmount;
    color = mix(color, vec3(1.0), cloud * 0.9);

    FragColor = vec4(color * vColor, 1.0);
}
