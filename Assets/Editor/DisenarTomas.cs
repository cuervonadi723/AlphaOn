using System.Collections.Generic;
using UnityEngine;

// Elige automaticamente una buena toma de camara para un objeto (cabaña, antena, camioneta).
//
// Prueba muchas posiciones alrededor del objeto y, para cada una, "mira" el cuadro
// lanzando rayos (una grilla de 5x5 dentro del campo de vision). Cada rayo suma o resta:
//   + pega en el objeto, en arboles/construcciones, en agua o en suelo cercano
//   + pega en algo lejano que la niebla ya tapa
//   - pega en terreno pelado a media distancia (cerros sin arboles)
//   - pega en la montaña de fondo (FondoMontaña)
//   - no pega en nada cerca del horizonte (borde del mapa / cielo pelado)
// Los rayos que miran bien hacia arriba (cielo) no cuentan.
// Se descartan posiciones con el objeto tapado o con la camara metida en un arbol.
public static class DisenarTomas
{
    public struct Pose
    {
        public Vector3 posicion;
        public Quaternion rotacion;
    }

    public struct Resultado
    {
        public bool ok;
        public Pose inicio;
        public Pose fin;
        public float puntaje;   // -1 (muy mala) .. 1 (excelente)
    }

    public class Sujeto
    {
        public string nombre;
        public Transform raiz;
        public Bounds limites;
        public Vector3 mirarA;
        public float[] distancias;
        public float[] alturas;
        public bool premiarArbolesCerca;   // "vista desde el bosque": arboles enmarcando
    }

    enum Golpe { Nada, Sujeto, Bueno, Malo, Terreno, Agua }

    struct Ocluyente
    {
        public Bounds limites;
        public Bounds nucleo;   // version achicada (tronco + centro de la copa) para chequear visibilidad
        public bool malo;
    }

    static List<Ocluyente> ocluyentes = new List<Ocluyente>();
    static Terrain terreno;
    static Rect areaTerreno;
    static float nivelAgua;
    static float distanciaNiebla;

    const float ALCANCE = 300f;
    const float PASO_TERRENO = 2f;
    static readonly float[] DESVIO_HORIZONTAL = { -34f, -17f, 0f, 17f, 34f };
    static readonly float[] DESVIO_VERTICAL = { -14f, -7f, 0f, 7f, 14f };

    // Prepara los datos de la escena (una vez por generacion)
    public static void Preparar(Terrain t, float agua, float densidadNiebla, Transform montaniaMala, Transform aguaObjeto)
    {
        terreno = t;
        nivelAgua = agua;

        Vector3 o = t.transform.position;
        Vector3 s = t.terrainData.size;
        areaTerreno = new Rect(o.x, o.z, s.x, s.z);

        // Niebla exponencial cuadrada: a esta distancia queda menos del 12% visible
        distanciaNiebla = densidadNiebla > 0f ? Mathf.Sqrt(Mathf.Log(1f / 0.12f)) / densidadNiebla : 1000f;

        ocluyentes.Clear();

        foreach (Renderer r in Object.FindObjectsOfType<Renderer>())
        {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer))
                continue;

            if (!r.enabled || !r.gameObject.activeInHierarchy)
                continue;

            if (aguaObjeto != null && r.transform.IsChildOf(aguaObjeto))
                continue;

            bool malo = montaniaMala != null && r.transform.IsChildOf(montaniaMala);
            Bounds b = r.bounds;

            // Objetos gigantes (planos, cielos) no cuentan como arboles/construcciones
            if (!malo && Mathf.Max(b.size.x, b.size.y, b.size.z) > 80f)
                continue;

            Bounds nucleo = new Bounds(b.center, b.size * 0.55f);
            ocluyentes.Add(new Ocluyente { limites = b, nucleo = nucleo, malo = malo });
        }
    }

    public static Resultado Elegir(Sujeto sujeto)
    {
        Resultado mejor = new Resultado { ok = false, puntaje = float.MinValue };

        // Solo los ocluyentes de la zona (lo que esta mas lejos lo tapa la niebla)
        List<Ocluyente> cerca = new List<Ocluyente>();
        foreach (Ocluyente oc in ocluyentes)
        {
            // El propio objeto no es un obstaculo (ej: la antena es hija de la montaña)
            if (sujeto.limites.Contains(oc.limites.center) && oc.limites.size.magnitude <= sujeto.limites.size.magnitude * 1.05f)
                continue;

            if (oc.malo || (oc.limites.center - sujeto.limites.center).sqrMagnitude < 260f * 260f)
                cerca.Add(oc);
        }

        Vector3 centro = sujeto.limites.center;

        for (int a = 0; a < 24; a++)
        {
            float angulo = a * 15f * Mathf.Deg2Rad;
            Vector3 afuera = new Vector3(Mathf.Cos(angulo), 0f, Mathf.Sin(angulo));

            foreach (float distancia in sujeto.distancias)
            {
                foreach (float altura in sujeto.alturas)
                {
                    Vector3 pos = centro + afuera * (distancia + Mathf.Max(sujeto.limites.extents.x, sujeto.limites.extents.z));
                    pos.y = SueloOAgua(pos) + altura;

                    float pInicio = Evaluar(pos, sujeto, cerca);
                    if (pInicio < -5f)
                        continue;

                    // El "Fin" es un travelling corto: de costado y un poco mas cerca
                    Vector3 tangente = new Vector3(-afuera.z, 0f, afuera.x);
                    for (int lado = -1; lado <= 1; lado += 2)
                    {
                        Vector3 posFin = pos + tangente * (3.5f * lado) - afuera * 1.5f;
                        posFin.y = SueloOAgua(posFin) + altura + 0.3f;

                        float pFin = Evaluar(posFin, sujeto, cerca);
                        if (pFin < -5f)
                            continue;

                        float total = (pInicio + pFin) * 0.5f;
                        if (total > mejor.puntaje)
                        {
                            mejor.ok = true;
                            mejor.puntaje = total;
                            mejor.inicio = new Pose { posicion = pos, rotacion = Mirar(pos, sujeto.mirarA) };
                            mejor.fin = new Pose { posicion = posFin, rotacion = Mirar(posFin, sujeto.mirarA) };
                        }
                    }
                }
            }
        }

        return mejor;
    }

    static Quaternion Mirar(Vector3 desde, Vector3 hacia)
    {
        Vector3 d = hacia - desde;
        return Quaternion.LookRotation(d.sqrMagnitude > 0.01f ? d.normalized : Vector3.forward, Vector3.up);
    }

    // Puntaje de una posicion de camara mirando al sujeto. Menor a -5 = descartada.
    static float Evaluar(Vector3 pos, Sujeto sujeto, List<Ocluyente> cerca)
    {
        // Dentro del mapa y con margen
        if (!areaTerreno.Contains(new Vector2(pos.x, pos.z)) ||
            pos.x < areaTerreno.xMin + 15f || pos.x > areaTerreno.xMax - 15f ||
            pos.z < areaTerreno.yMin + 15f || pos.z > areaTerreno.yMax - 15f)
            return -10f;

        // La camara no puede estar metida en un arbol o una pared.
        // (La montaña de fondo se chequea con sus colliders reales: su caja es enorme)
        foreach (Ocluyente oc in cerca)
            if (!oc.malo && oc.nucleo.Contains(pos))
                return -10f;

        if (Physics.CheckSphere(pos, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return -10f;

        // El sujeto tiene que verse (nada solido en el medio)
        Vector3 aSujeto = sujeto.mirarA - pos;
        float distSujeto = aSujeto.magnitude;
        Ray rayoSujeto = new Ray(pos, aSujeto / distSujeto);

        foreach (Ocluyente oc in cerca)
        {
            float d;
            if (!oc.malo && oc.nucleo.IntersectRay(rayoSujeto, out d) && d > 0.5f && d < distSujeto - 2f)
                return -10f;
        }

        if (TerrenoTapa(pos, rayoSujeto.direction, distSujeto - 2f))
            return -10f;

        // Colliders reales en el medio (montaña, paredes, troncos)
        foreach (RaycastHit h in Physics.RaycastAll(rayoSujeto, distSujeto - 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.collider is TerrainCollider)
                continue;

            if (sujeto.raiz != null && h.collider.transform.IsChildOf(sujeto.raiz))
                continue;

            if (sujeto.limites.Contains(h.point))
                continue;

            return -10f;
        }

        Quaternion rot = Mirar(pos, sujeto.mirarA);
        float suma = 0f;
        int contados = 0;
        int arbolesCerca = 0;

        foreach (float dv in DESVIO_VERTICAL)
        {
            foreach (float dh in DESVIO_HORIZONTAL)
            {
                Vector3 dir = rot * Quaternion.Euler(dv, dh, 0f) * Vector3.forward;
                float elevacion = Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg;

                // Mirando al cielo: no importa
                if (elevacion > 14f)
                    continue;

                float distancia;
                Golpe g = Lanzar(pos, dir, sujeto, cerca, out distancia);
                contados++;

                switch (g)
                {
                    case Golpe.Sujeto:
                        suma += 1f;
                        break;
                    case Golpe.Agua:
                        suma += 0.8f;
                        break;
                    case Golpe.Bueno:
                        suma += distancia < distanciaNiebla ? 1f : 0.4f;
                        if (distancia < 20f) arbolesCerca++;
                        break;
                    case Golpe.Terreno:
                        if (distancia < 30f) suma += 0.5f;                       // suelo cercano: normal
                        else if (distancia < distanciaNiebla * 0.9f) suma -= 1f;  // cerro pelado a la vista
                        else suma += 0.2f;                                       // lo tapa la niebla
                        break;
                    case Golpe.Malo:
                        suma += distancia < distanciaNiebla ? -1.6f : 0f;
                        break;
                    case Golpe.Nada:
                        if (elevacion < 6f) suma -= 1.4f;                       // horizonte / borde del mapa
                        break;
                }
            }
        }

        if (contados == 0)
            return -10f;

        float puntaje = suma / contados;

        if (sujeto.premiarArbolesCerca)
            puntaje += 0.3f * arbolesCerca / contados;

        return puntaje;
    }

    static Golpe Lanzar(Vector3 o, Vector3 d, Sujeto sujeto, List<Ocluyente> cerca, out float distancia)
    {
        Ray rayo = new Ray(o, d);
        float mejor = ALCANCE;
        Golpe tipo = Golpe.Nada;

        float t;
        if (sujeto.limites.IntersectRay(rayo, out t) && t > 0.3f && t < mejor)
        {
            mejor = t;
            tipo = Golpe.Sujeto;
        }

        foreach (Ocluyente oc in cerca)
        {
            if (oc.limites.IntersectRay(rayo, out t) && t > 0.3f && t < mejor)
            {
                mejor = t;
                tipo = oc.malo ? Golpe.Malo : Golpe.Bueno;
            }
        }

        // Terreno: avanzo por el rayo hasta chocar el suelo (o el agua)
        for (float s = PASO_TERRENO; s < mejor; s += PASO_TERRENO)
        {
            Vector3 p = o + d * s;

            if (!areaTerreno.Contains(new Vector2(p.x, p.z)))
                continue;   // fuera del mapa: no hay suelo

            float suelo = Altura(p);

            if (p.y < Mathf.Max(suelo, nivelAgua))
            {
                distancia = s;
                return suelo < nivelAgua ? Golpe.Agua : Golpe.Terreno;
            }
        }

        distancia = mejor;
        return tipo;
    }

    static bool TerrenoTapa(Vector3 o, Vector3 d, float hasta)
    {
        for (float s = PASO_TERRENO; s < hasta; s += PASO_TERRENO)
        {
            Vector3 p = o + d * s;
            if (areaTerreno.Contains(new Vector2(p.x, p.z)) && p.y < Altura(p) - 0.3f)
                return true;
        }
        return false;
    }

    static float Altura(Vector3 p)
    {
        return terreno.SampleHeight(p) + terreno.transform.position.y;
    }

    static float SueloOAgua(Vector3 p)
    {
        return Mathf.Max(Altura(p), nivelAgua);
    }

    // Limites de todos los renderers de un objeto (y sus hijos)
    public static bool Limites(GameObject go, out Bounds limites)
    {
        limites = new Bounds();
        bool hay = false;

        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer))
                continue;

            if (!hay)
            {
                limites = r.bounds;
                hay = true;
            }
            else
            {
                limites.Encapsulate(r.bounds);
            }
        }

        return hay;
    }
}
