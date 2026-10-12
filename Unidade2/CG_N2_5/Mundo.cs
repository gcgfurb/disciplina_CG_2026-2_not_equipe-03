/*
 As constantes dos pré-processors estão nos arquivos ".csproj"
 desse projeto e da CG_Biblioteca.
*/

using CG_Biblioteca;
using OpenTK.Graphics.OpenGL4;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.Windowing.Desktop;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace gcgcg
{
  public class Mundo : GameWindow
  {
    private static Objeto mundo = null;

    private char rotuloAtual = '?';
    private Objeto objetoSelecionado = null;
    private Transformacao4D matrizGrafo = new();

    // Objetos do joystick virtual.
    private Circulo circuloMaior;
    private Circulo circuloMenor;
    private Ponto pontoCentroMenor;
    private Retangulo bboxInterna;

    // Centro e raio do círculo maior: a área onde o centro do menor pode andar.
    private readonly Ponto4D centroMaior = new(0.3, 0.3);
    private const double raioMaior = 0.3;
    private const double raioMenor = 0.1;

    // Centro atual do círculo menor (começa junto com o centro do maior).
    private Ponto4D centroMenor = new(0.3, 0.3);

    // Quanto o círculo menor anda a cada toque em C/B/E/D.
    private const double passo = 0.01;

#if CG_Gizmo
    // Eixos do SRU: só a parte positiva de X e Y (e Z), cada um com 0.5 de comprimento.
    private readonly float[] _sruEixos =
    [
       0.0f,  0.0f,  0.0f, /* X- */      0.5f,  0.0f,  0.0f, /* X+ */
       0.0f,  0.0f,  0.0f, /* Y- */      0.0f,  0.5f,  0.0f, /* Y+ */
       0.0f,  0.0f,  0.0f, /* Z- */      0.0f,  0.0f,  0.5f  /* Z+ */
    ];
    private int _vertexBufferObject_sruEixos;
    private int _vertexArrayObject_sruEixos;
#endif

    private Shader _shaderVermelha;
    private Shader _shaderVerde;
    private Shader _shaderAzul;

    public Mundo(GameWindowSettings gameWindowSettings, NativeWindowSettings nativeWindowSettings)
      : base(gameWindowSettings, nativeWindowSettings)
    {
      mundo ??= new Objeto(null, ref rotuloAtual); //padrão Singleton
    }

    protected override void OnLoad()
    {
      base.OnLoad();

      Utilitario.Diretivas();

      // Fundo preto, igual ao executável de referência do professor.
      GL.ClearColor(0.0f, 0.0f, 0.0f, 1.0f);

      #region Cores
      _shaderVermelha = new Shader("Shaders/shader.vert", "Shaders/shaderVermelha.frag");
      _shaderVerde = new Shader("Shaders/shader.vert", "Shaders/shaderVerde.frag");
      _shaderAzul = new Shader("Shaders/shader.vert", "Shaders/shaderAzul.frag");
      #endregion

#if CG_Gizmo
      #region Eixos: SRU
      _vertexBufferObject_sruEixos = GL.GenBuffer();
      GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBufferObject_sruEixos);
      GL.BufferData(BufferTarget.ArrayBuffer, _sruEixos.Length * sizeof(float), _sruEixos, BufferUsageHint.StaticDraw);
      _vertexArrayObject_sruEixos = GL.GenVertexArray();
      GL.BindVertexArray(_vertexArrayObject_sruEixos);
      GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 3 * sizeof(float), 0);
      GL.EnableVertexAttribArray(0);
      #endregion
#endif

      #region Objeto: círculo maior (limite do joystick)
      circuloMaior = new Circulo(mundo, ref rotuloAtual, raioMaior, centroMaior)
      {
        PrimitivaTipo = PrimitiveType.LineLoop
      };
      #endregion

      #region Objeto: BBox interna do círculo maior
      // É o maior quadrado que cabe dentro do círculo. O canto dele fica no ângulo de 45 graus,
      // então metade do lado = raio * cos(45). GerarPtosCirculoSimetrico faz exatamente essa conta.
      double meioLado = Matematica.GerarPtosCirculoSimetrico(raioMaior);
      bboxInterna = new Retangulo(mundo, ref rotuloAtual,
        new Ponto4D(centroMaior.X - meioLado, centroMaior.Y - meioLado),
        new Ponto4D(centroMaior.X + meioLado, centroMaior.Y + meioLado))
      {
        PrimitivaTipo = PrimitiveType.LineLoop
      };
      #endregion

      #region Objeto: círculo menor (a "alavanca") e o ponto do seu centro
      circuloMenor = new Circulo(mundo, ref rotuloAtual, raioMenor, centroMenor)
      {
        PrimitivaTipo = PrimitiveType.LineLoop
      };
      pontoCentroMenor = new Ponto(mundo, ref rotuloAtual, centroMenor)
      {
        PrimitivaTamanho = 10
      };
      #endregion

      // O círculo maior fica selecionado só para mostrar a BBox dele (gizmo amarelo).
      objetoSelecionado = circuloMaior;
    }

    protected override void OnRenderFrame(FrameEventArgs e)
    {
      base.OnRenderFrame(e);

      GL.Clear(ClearBufferMask.ColorBufferBit);

      matrizGrafo.AtribuirIdentidade();
      mundo.Desenhar(matrizGrafo, objetoSelecionado);

#if CG_Gizmo
      Gizmo_Sru3D();
#endif
      SwapBuffers();
    }

    protected override void OnUpdateFrame(FrameEventArgs e)
    {
      base.OnUpdateFrame(e);

      #region Teclado
      var estadoTeclado = KeyboardState;
      if (estadoTeclado.IsKeyPressed(Keys.Escape))
        Close();

      // T: imprime os pontos do objeto no console (apoio para depurar).
      if (estadoTeclado.IsKeyPressed(Keys.T) && objetoSelecionado != null)
        System.Console.WriteLine(objetoSelecionado);

      // C/B/E/D: tenta mover o centro do círculo menor.
      if (estadoTeclado.IsKeyPressed(Keys.C))
        MoverCirculoMenor(0, passo);
      if (estadoTeclado.IsKeyPressed(Keys.B))
        MoverCirculoMenor(0, -passo);
      if (estadoTeclado.IsKeyPressed(Keys.E))
        MoverCirculoMenor(-passo, 0);
      if (estadoTeclado.IsKeyPressed(Keys.D))
        MoverCirculoMenor(passo, 0);
      #endregion
    }

    protected override void OnResize(ResizeEventArgs e)
    {
      base.OnResize(e);
      GL.Viewport(0, 0, FramebufferSize.X, FramebufferSize.Y);
    }

    protected override void OnUnload()
    {
      mundo.OnUnload();

      GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
      GL.BindVertexArray(0);
      GL.UseProgram(0);

#if CG_Gizmo
      GL.DeleteBuffer(_vertexBufferObject_sruEixos);
      GL.DeleteVertexArray(_vertexArrayObject_sruEixos);
#endif

      GL.DeleteProgram(_shaderVermelha.Handle);
      GL.DeleteProgram(_shaderVerde.Handle);
      GL.DeleteProgram(_shaderAzul.Handle);

      base.OnUnload();
    }

    // Move o centro do círculo menor só se a nova posição continuar dentro do círculo maior.
    // Ordem pedida no enunciado:
    //   1) teste rápido pela BBox interna (só comparações, sem conta nenhuma);
    //   2) se ficou fora da BBox interna, cálculo da distância euclidiana SEM raiz.
    private void MoverCirculoMenor(double dx, double dy)
    {
      Ponto4D novoCentro = new(centroMenor.X + dx, centroMenor.Y + dy);

      bool podeMover;
      // 1) BBox interna: se o centro está dentro do quadrado inscrito, com certeza está
      //    dentro do círculo, então nem precisa calcular distância.
      if (bboxInterna.Bbox().Dentro(novoCentro))
      {
        podeMover = true;
      }
      else
      {
        // 2) Distância ao quadrado comparada com raio ao quadrado.
        //    Não uso a raiz porque comparar d² <= r² dá o mesmo resultado e é mais barato.
        podeMover = Matematica.DistanciaQuadrado(centroMaior, novoCentro) <= raioMaior * raioMaior;
      }

      if (podeMover)
      {
        centroMenor = novoCentro;
        circuloMenor.Atualizar(centroMenor);       // regera os pontos do círculo no novo centro
        pontoCentroMenor.PontosAlterar(centroMenor, 0); // move o ponto do centro
      }
    }

    private void Gizmo_Sru3D()
    {
#if CG_Gizmo
#if CG_OpenGL
      var transform = Matrix4.Identity;
      GL.BindVertexArray(_vertexArrayObject_sruEixos);
      // EixoX
      _shaderVermelha.SetMatrix4("transform", transform);
      _shaderVermelha.Use();
      GL.DrawArrays(PrimitiveType.Lines, 0, 2);
      // EixoY
      _shaderVerde.SetMatrix4("transform", transform);
      _shaderVerde.Use();
      GL.DrawArrays(PrimitiveType.Lines, 2, 2);
      // EixoZ
      _shaderAzul.SetMatrix4("transform", transform);
      _shaderAzul.Use();
      GL.DrawArrays(PrimitiveType.Lines, 4, 2);
#endif
#endif
    }

  }
}
