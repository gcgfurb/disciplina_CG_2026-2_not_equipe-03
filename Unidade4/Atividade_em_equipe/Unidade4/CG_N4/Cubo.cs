//https://github.com/mono/opentk/blob/main/Source/Examples/Shapes/Old/Cube.cs

using CG_Biblioteca;
using OpenTK.Graphics.OpenGL4;
using System.Collections.Generic;

namespace gcgcg
{
  internal class Cubo : Objeto
  {
    // cantos do cubo de lado 2, centro na origem
    private readonly Ponto4D[] vertices =
    [
      new Ponto4D(-1.0, -1.0,  1.0),  // 0
      new Ponto4D( 1.0, -1.0,  1.0),  // 1
      new Ponto4D( 1.0,  1.0,  1.0),  // 2
      new Ponto4D(-1.0,  1.0,  1.0),  // 3
      new Ponto4D(-1.0, -1.0, -1.0),  // 4
      new Ponto4D( 1.0, -1.0, -1.0),  // 5
      new Ponto4D( 1.0,  1.0, -1.0),  // 6
      new Ponto4D(-1.0,  1.0, -1.0)   // 7
    ];

    // normal (x, y, z) e textura (u, v) de cada vértice
    private readonly List<float> normaisTextura = [];
    private int _vertexBufferObject_normaisTextura;
    // a imagem tem 3 fotos lado a lado
    private const int quadrosTextura = 3;

    public Cubo(Objeto _paiRef, ref char _rotulo) : base(_paiRef, ref _rotulo)
    {
      // Triangles: 2 triângulos por face (o TriangleFan ligava tudo no vértice 0)
      PrimitivaTipo = PrimitiveType.Triangles;
      PrimitivaTamanho = 1;

      // faces em sentido anti-horário vistas de fora; faces opostas com a mesma foto
      FaceAdicionar(0, 1, 2, 3, 0, 0, 1, 0);   // frente  - foto 1
      FaceAdicionar(3, 2, 6, 7, 0, 1, 0, 2);   // cima    - foto 3
      FaceAdicionar(5, 4, 7, 6, 0, 0, -1, 0);  // fundo   - foto 1
      FaceAdicionar(4, 0, 3, 7, -1, 0, 0, 1);  // esquerda - foto 2
      FaceAdicionar(4, 5, 1, 0, 0, -1, 0, 2);  // baixo   - foto 3
      FaceAdicionar(1, 5, 6, 2, 1, 0, 0, 1);   // direita - foto 2

      // buffer das normais e texturas
      _vertexBufferObject_normaisTextura = GL.GenBuffer();
      GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBufferObject_normaisTextura);
      GL.BufferData(BufferTarget.ArrayBuffer, normaisTextura.Count * sizeof(float), normaisTextura.ToArray(), BufferUsageHint.StaticDraw);

      Atualizar();
    }

    // adiciona a face (a, b, c, d) como os triângulos (a, b, c) e (a, c, d)
    private void FaceAdicionar(int a, int b, int c, int d, float nx, float ny, float nz, int quadro)
    {
      // textura só no pedaço da foto escolhida
      float inicio = quadro / (float)quadrosTextura;
      float largura = 1.0f / quadrosTextura;
      float[,] uv = { { inicio, 0 }, { inicio + largura, 0 }, { inicio + largura, 1 }, { inicio, 1 } };
      int[] cantos = { a, b, c, d };
      int[] ordem = { 0, 1, 2, 0, 2, 3 };

      foreach (int i in ordem)
      {
        base.pontosLista.Add(vertices[cantos[i]]);
        normaisTextura.AddRange([nx, ny, nz, uv[i, 0], uv[i, 1]]);
      }
    }

    // liga normal (location 1) e textura (location 2) no VAO do Objeto
    protected override void AtributosAdicionar()
    {
      if (_vertexBufferObject_normaisTextura == 0)
        return;

      GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBufferObject_normaisTextura);
      GL.VertexAttribPointer(1, 3, VertexAttribPointerType.Float, false, 5 * sizeof(float), 0);
      GL.EnableVertexAttribArray(1);
      GL.VertexAttribPointer(2, 2, VertexAttribPointerType.Float, false, 5 * sizeof(float), 3 * sizeof(float));
      GL.EnableVertexAttribArray(2);
    }

    private void Atualizar()
    {

      base.ObjetoAtualizar();
    }

#if CG_DEBUG
    public override string ToString()
    {
      string retorno;
      retorno = "__ Objeto Cubo _ Tipo: " + PrimitivaTipo + " _ Tamanho: " + PrimitivaTamanho + "\n";
      retorno += base.ImprimeToString();
      return (retorno);
    }
#endif

  }
}
