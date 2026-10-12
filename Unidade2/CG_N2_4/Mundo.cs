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

    // Guardo a spline com o tipo dela para chamar AtualizarSpline e SplineQtdPto.
    private SplineBezier spline;

    // Quanto o ponto de controle anda a cada toque em C/B/E/D.
    private const double passo = 0.05;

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

      // Fundo cinza (0.5, 0.5, 0.5), igual ao executável de referência do professor.
      GL.ClearColor(0.5f, 0.5f, 0.5f, 1.0f);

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

      #region Objeto: spline de Bézier
      // A própria spline cria seus filhos: pontos de controle e poliedro de controle.
      spline = new SplineBezier(mundo, ref rotuloAtual);
      objetoSelecionado = spline;
      #endregion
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

      // Espaço: seleciona o próximo ponto de controle (fica vermelho).
      if (estadoTeclado.IsKeyPressed(Keys.Space))
        spline.AtualizarSpline(new Ponto4D(), true);

      // C/B/E/D: move o ponto de controle selecionado (Cima, Baixo, Esquerda, Direita).
      if (estadoTeclado.IsKeyPressed(Keys.C))
        spline.AtualizarSpline(new Ponto4D(0, passo), false);
      if (estadoTeclado.IsKeyPressed(Keys.B))
        spline.AtualizarSpline(new Ponto4D(0, -passo), false);
      if (estadoTeclado.IsKeyPressed(Keys.E))
        spline.AtualizarSpline(new Ponto4D(-passo, 0), false);
      if (estadoTeclado.IsKeyPressed(Keys.D))
        spline.AtualizarSpline(new Ponto4D(passo, 0), false);

      // "+" aumenta e "," diminui a quantidade de pontos calculados na spline.
      // No teclado ABNT o "+" fica na tecla Equal; também aceito o "+" e o "-" do teclado numérico
      // e o "-" normal (o executável de referência usa o "-" para diminuir).
      if (estadoTeclado.IsKeyPressed(Keys.Equal) || estadoTeclado.IsKeyPressed(Keys.KeyPadAdd))
        spline.SplineQtdPto(1);
      if (estadoTeclado.IsKeyPressed(Keys.Comma) || estadoTeclado.IsKeyPressed(Keys.Minus) || estadoTeclado.IsKeyPressed(Keys.KeyPadSubtract))
        spline.SplineQtdPto(-1);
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
