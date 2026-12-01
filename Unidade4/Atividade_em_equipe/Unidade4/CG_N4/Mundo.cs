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
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

//FIXME: padrão Singleton

namespace gcgcg
{
  public class Mundo : GameWindow
  {
    private static Objeto mundo = null;

    private char rotuloAtual = '?';
    private Dictionary<char, Objeto> grafoLista = [];

    private Cubo cuboMaior;
    private Cubo cuboMenor;

    // órbita do cubo menor: raio fora do cubo maior, 45 graus por segundo
    private const double raioOrbita = 2.2;
    private const double velocidadeOrbita = 45.0;
    private const double escalaCuboMenor = 0.3;

#if CG_Gizmo
    // eixos com tamanho 2 para aparecerem fora do cubo maior
    private readonly float[] _sruEixos =
    [
       0.0f,  0.0f,  0.0f, /* X- */      2.0f,  0.0f,  0.0f, /* X+ */
       0.0f,  0.0f,  0.0f, /* Y- */      0.0f,  2.0f,  0.0f, /* Y+ */
       0.0f,  0.0f,  0.0f, /* Z- */      0.0f,  0.0f,  2.0f  /* Z+ */
    ];
    private int _vertexBufferObject_sruEixos;
    private int _vertexArrayObject_sruEixos;

    // FPS
    private int frames = 0;
    private Stopwatch stopwatch = new();
#endif

    private Shader _shaderBranca;
    private Shader _shaderVermelha;
    private Shader _shaderVerde;
    private Shader _shaderAzul;
    private Shader _shaderAmarela;

    // um shader por tecla (0 a 6)
    private readonly Shader[] _shaderIluminacao = new Shader[7];
    private readonly string[] nomesIluminacao =
    [
      "0 - sem iluminação",
      "1 - 2-BasicLighting",
      "2 - 4-LightingMaps",
      "3 - 5-LightCasters-DirectionalLights",
      "4 - 5-LightCasters-PointLights",
      "5 - 5-LightCasters-Spotlight",
      "6 - 6-MultipleLights"
    ];
    private int iluminacaoAtual = 1;

    private Texture _texturaEquipe;
    private Texture _texturaEspecular;

    // câmera orbital (coordenadas esféricas em volta da origem)
    private Camera _camera;
    private float cameraRaio;
    private float cameraAnguloHorizontal;
    private float cameraAnguloVertical;
    private const float sensibilidadeMouse = 0.3f;

    // posições do LearnOpenTK x2 (lá o cubo tem lado 1, aqui lado 2)
    private readonly Vector3 posicaoLuz = new(2.4f, 2.0f, 4.0f);
    private readonly Vector3[] posicoesLuzesPontuais =
    [
      new Vector3(1.4f, 0.4f, 4.0f),
      new Vector3(4.6f, -6.6f, -8.0f),
      new Vector3(-8.0f, 4.0f, -24.0f),
      new Vector3(0.0f, 0.0f, -6.0f)
    ];
    // atenuação para alcance 100 (cena 2x maior que a do exemplo)
    private const float atenuacaoConstante = 1.0f;
    private const float atenuacaoLinear = 0.045f;
    private const float atenuacaoQuadratica = 0.0075f;

    public Mundo(GameWindowSettings gameWindowSettings, NativeWindowSettings nativeWindowSettings)
      : base(gameWindowSettings, nativeWindowSettings)
    {
      mundo ??= new Objeto(null, ref rotuloAtual); //padrão Singleton
    }

    protected override void OnLoad()
    {
      base.OnLoad();

#if CG_DEBUG
      ImprimirVersoesOpenGLShader();
#endif
      Utilitario.Diretivas();
#if CG_DEBUG
      Console.WriteLine("Tamanho interno da janela de desenho: " + FramebufferSize.X + "x" + FramebufferSize.Y);
#endif

      GL.ClearColor(0.0f, 0.0f, 0.0f, 1.0f);

      // textura e luz são feitas nos shaders, por isso não tem Enable(Texture2D/Lighting)
      GL.Enable(EnableCap.DepthTest);
      GL.Enable(EnableCap.CullFace);

      #region Cores
      _shaderBranca = new Shader("Shaders/shader.vert", "Shaders/shaderBranca.frag");
      _shaderVermelha = new Shader("Shaders/shader.vert", "Shaders/shaderVermelha.frag");
      _shaderVerde = new Shader("Shaders/shader.vert", "Shaders/shaderVerde.frag");
      _shaderAzul = new Shader("Shaders/shader.vert", "Shaders/shaderAzul.frag");
      _shaderAmarela = new Shader("Shaders/shader.vert", "Shaders/shaderAmarela.frag");
      #endregion

      #region Iluminação
      _shaderIluminacao[0] = new Shader("Shaders/iluminacao.vert", "Shaders/semIluminacao.frag");
      _shaderIluminacao[1] = new Shader("Shaders/iluminacao.vert", "Shaders/basicLighting.frag");
      _shaderIluminacao[2] = new Shader("Shaders/iluminacao.vert", "Shaders/lightingMaps.frag");
      _shaderIluminacao[3] = new Shader("Shaders/iluminacao.vert", "Shaders/directionalLights.frag");
      _shaderIluminacao[4] = new Shader("Shaders/iluminacao.vert", "Shaders/pointLights.frag");
      _shaderIluminacao[5] = new Shader("Shaders/iluminacao.vert", "Shaders/spotlight.frag");
      _shaderIluminacao[6] = new Shader("Shaders/iluminacao.vert", "Shaders/multipleLights.frag");
      #endregion

      #region Texturas
      _texturaEquipe = Texture.LoadFromFile("Imagens/equipe.png");
      _texturaEspecular = Texture.LoadFromFile("Imagens/equipe_especular.png");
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

      stopwatch.Start();
      #endregion
#endif

      #region Objeto: cubo maior
      cuboMaior = new Cubo(mundo, ref rotuloAtual);
      #endregion

      #region Objeto: cubo menor
      // escala e translada para o raio da órbita
      cuboMenor = new Cubo(mundo, ref rotuloAtual);
      cuboMenor.MatrizEscalaXYZ(escalaCuboMenor, escalaCuboMenor, escalaCuboMenor);
      cuboMenor.MatrizTranslacaoXYZ(raioOrbita, 0, 0);
      #endregion

      #region Câmera sintética
      _camera = new Camera(Vector3.UnitZ * 8, FramebufferSize.X / (float)FramebufferSize.Y);
      _camera.Fov = 45.0f;
      CameraReiniciar();
      #endregion

      IluminacaoAplicar();
      AjudaImprimir();
    }

    protected override void OnRenderFrame(FrameEventArgs e)
    {
      base.OnRenderFrame(e);

      GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

      IluminacaoAtualizarUniforms();

      // foto na unidade 0 e especular na unidade 1
      _texturaEquipe.Use(TextureUnit.Texture0);
      _texturaEspecular.Use(TextureUnit.Texture1);

      mundo.Desenhar(new Transformacao4D(), _camera);

#if CG_Gizmo
      Gizmo_Sru3D();

      frames++;
      if (stopwatch.ElapsedMilliseconds >= 1000)
      {
#if CG_DEBUG
        // Console.WriteLine($"FPS: {frames}");
#endif
        frames = 0;
        stopwatch.Restart();
      }
#endif
      SwapBuffers();
    }

    protected override void OnUpdateFrame(FrameEventArgs e)
    {
      base.OnUpdateFrame(e);

      #region Órbita do cubo menor
      // ângulo positivo em Z = anti-horário; vezes o tempo do quadro
      cuboMenor.MatrizRotacao(velocidadeOrbita * e.Time);
      #endregion

      #region Teclado
      var estadoTeclado = KeyboardState;
      if (estadoTeclado.IsKeyPressed(Keys.Escape))
        Close();
      if (estadoTeclado.IsKeyPressed(Keys.H))
        AjudaImprimir();
      if (estadoTeclado.IsKeyPressed(Keys.G))
        mundo.GrafocenaImprimir("");
      if (estadoTeclado.IsKeyPressed(Keys.P))
        Console.WriteLine(cuboMenor.ToString());
      if (estadoTeclado.IsKeyPressed(Keys.Z))
        CameraReiniciar();

      // teclas 0 a 6 trocam a iluminação
      for (int i = 0; i <= 6; i++)
      {
        if (estadoTeclado.IsKeyPressed(Keys.D0 + i) || estadoTeclado.IsKeyPressed(Keys.KeyPad0 + i))
        {
          iluminacaoAtual = i;
          IluminacaoAplicar();
        }
      }
      #endregion

      #region Mouse: câmera sintética
      // botão esquerdo arrastando gira a câmera
      if (MouseState.IsButtonDown(MouseButton.Left))
      {
        cameraAnguloHorizontal -= MouseState.Delta.X * sensibilidadeMouse;
        cameraAnguloVertical += MouseState.Delta.Y * sensibilidadeMouse;
        // limite de 85 graus para não virar de cabeça para baixo
        cameraAnguloVertical = MathHelper.Clamp(cameraAnguloVertical, -85.0f, 85.0f);
        CameraAtualizar();
      }
      // rodinha aproxima e afasta
      if (MouseState.ScrollDelta.Y != 0)
      {
        cameraRaio = MathHelper.Clamp(cameraRaio - MouseState.ScrollDelta.Y * 0.5f, 3.0f, 20.0f);
        CameraAtualizar();
      }
      #endregion
    }

    // posição inicial da câmera
    private void CameraReiniciar()
    {
      cameraRaio = 8.0f;
      cameraAnguloHorizontal = 30.0f;
      cameraAnguloVertical = 20.0f;
      CameraAtualizar();
    }

    // posiciona a câmera na esfera olhando para a origem
    private void CameraAtualizar()
    {
      float horizontal = MathHelper.DegreesToRadians(cameraAnguloHorizontal);
      float vertical = MathHelper.DegreesToRadians(cameraAnguloVertical);

      // esféricas -> cartesianas
      _camera.Position = new Vector3(
        cameraRaio * MathF.Cos(vertical) * MathF.Sin(horizontal),
        cameraRaio * MathF.Sin(vertical),
        cameraRaio * MathF.Cos(vertical) * MathF.Cos(horizontal));

      // direção até a origem convertida em Pitch e Yaw da Camera
      Vector3 frente = Vector3.Normalize(-_camera.Position);
      _camera.Pitch = MathHelper.RadiansToDegrees(MathF.Asin(frente.Y));
      _camera.Yaw = MathHelper.RadiansToDegrees(MathF.Atan2(frente.Z, frente.X));
    }

    // troca o shader dos cubos
    private void IluminacaoAplicar()
    {
      cuboMaior.ShaderObjeto = _shaderIluminacao[iluminacaoAtual];
      cuboMenor.ShaderObjeto = _shaderIluminacao[iluminacaoAtual];

      Title = "CG_N4 | iluminação: " + nomesIluminacao[iluminacaoAtual];
      Console.WriteLine("Iluminação: " + nomesIluminacao[iluminacaoAtual]);
    }

    // envia os valores da luz para o shader (valores do LearnOpenTK)
    private void IluminacaoAtualizarUniforms()
    {
      Shader shader = _shaderIluminacao[iluminacaoAtual];

      // material
      shader.SetInt("material.diffuse", 0);
      shader.SetInt("material.specular", 1);
      shader.SetFloat("material.shininess", 32.0f);
      shader.SetVector3("viewPos", _camera.Position);

      // cone da lanterna
      float corteInterno = MathF.Cos(MathHelper.DegreesToRadians(12.5f));
      float corteExterno = MathF.Cos(MathHelper.DegreesToRadians(17.5f));

      switch (iluminacaoAtual)
      {
        case 1: // BasicLighting
          shader.SetVector3("lightColor", new Vector3(1.0f, 1.0f, 1.0f));
          shader.SetVector3("lightPos", posicaoLuz);
          break;

        case 2: // LightingMaps
          shader.SetVector3("light.position", posicaoLuz);
          shader.SetVector3("light.ambient", new Vector3(0.2f));
          shader.SetVector3("light.diffuse", new Vector3(0.5f));
          shader.SetVector3("light.specular", new Vector3(1.0f));
          break;

        case 3: // DirectionalLights
          shader.SetVector3("light.direction", new Vector3(-0.2f, -1.0f, -0.3f));
          shader.SetVector3("light.ambient", new Vector3(0.2f));
          shader.SetVector3("light.diffuse", new Vector3(0.5f));
          shader.SetVector3("light.specular", new Vector3(1.0f));
          break;

        case 4: // PointLights
          shader.SetVector3("light.position", posicaoLuz);
          shader.SetFloat("light.constant", atenuacaoConstante);
          shader.SetFloat("light.linear", atenuacaoLinear);
          shader.SetFloat("light.quadratic", atenuacaoQuadratica);
          shader.SetVector3("light.ambient", new Vector3(0.2f));
          shader.SetVector3("light.diffuse", new Vector3(0.5f));
          shader.SetVector3("light.specular", new Vector3(1.0f));
          break;

        case 5: // Spotlight (lanterna na câmera)
          shader.SetVector3("light.position", _camera.Position);
          shader.SetVector3("light.direction", _camera.Front);
          shader.SetFloat("light.cutOff", corteInterno);
          shader.SetFloat("light.outerCutOff", corteExterno);
          shader.SetFloat("light.constant", atenuacaoConstante);
          shader.SetFloat("light.linear", atenuacaoLinear);
          shader.SetFloat("light.quadratic", atenuacaoQuadratica);
          shader.SetVector3("light.ambient", new Vector3(0.2f));
          shader.SetVector3("light.diffuse", new Vector3(0.5f));
          shader.SetVector3("light.specular", new Vector3(1.0f));
          break;

        case 6: // MultipleLights
          shader.SetVector3("dirLight.direction", new Vector3(-0.2f, -1.0f, -0.3f));
          shader.SetVector3("dirLight.ambient", new Vector3(0.05f));
          shader.SetVector3("dirLight.diffuse", new Vector3(0.4f));
          shader.SetVector3("dirLight.specular", new Vector3(0.5f));

          for (int i = 0; i < posicoesLuzesPontuais.Length; i++)
          {
            shader.SetVector3($"pointLights[{i}].position", posicoesLuzesPontuais[i]);
            shader.SetVector3($"pointLights[{i}].ambient", new Vector3(0.05f));
            shader.SetVector3($"pointLights[{i}].diffuse", new Vector3(0.8f));
            shader.SetVector3($"pointLights[{i}].specular", new Vector3(1.0f));
            shader.SetFloat($"pointLights[{i}].constant", atenuacaoConstante);
            shader.SetFloat($"pointLights[{i}].linear", atenuacaoLinear);
            shader.SetFloat($"pointLights[{i}].quadratic", atenuacaoQuadratica);
          }

          shader.SetVector3("spotLight.position", _camera.Position);
          shader.SetVector3("spotLight.direction", _camera.Front);
          shader.SetVector3("spotLight.ambient", new Vector3(0.0f));
          shader.SetVector3("spotLight.diffuse", new Vector3(1.0f));
          shader.SetVector3("spotLight.specular", new Vector3(1.0f));
          shader.SetFloat("spotLight.constant", atenuacaoConstante);
          shader.SetFloat("spotLight.linear", atenuacaoLinear);
          shader.SetFloat("spotLight.quadratic", atenuacaoQuadratica);
          shader.SetFloat("spotLight.cutOff", corteInterno);
          shader.SetFloat("spotLight.outerCutOff", corteExterno);
          break;
      }
    }

    // mostra as teclas no console
    private static void AjudaImprimir()
    {
      Console.WriteLine(" --- Ajuda / Teclas: ");
      Console.WriteLine(" [mouse esquerdo + arrastar] gira a câmera em volta do cubo maior");
      Console.WriteLine(" [rodinha do mouse] aproxima / afasta a câmera");
      Console.WriteLine(" [1] BasicLighting  [2] LightingMaps  [3] DirectionalLights");
      Console.WriteLine(" [4] PointLights    [5] Spotlight     [6] MultipleLights  [0] sem iluminação");
      Console.WriteLine(" [Z] câmera na posição inicial  [G] grafo de cena  [P] dados do cubo menor");
      Console.WriteLine(" [H] ajuda  [Escape] sair");
    }

    protected override void OnResize(ResizeEventArgs e)
    {
      base.OnResize(e);

#if CG_DEBUG
      Console.WriteLine("Tamanho interno da janela de desenho: " + FramebufferSize.X + "x" + FramebufferSize.Y);
#endif
      GL.Viewport(0, 0, FramebufferSize.X, FramebufferSize.Y);
      if (_camera != null)
        _camera.AspectRatio = FramebufferSize.X / (float)FramebufferSize.Y;
    }

    protected override void OnUnload()
    {
      mundo.OnUnload();

      GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
      GL.BindVertexArray(0);
      GL.UseProgram(0);

      GL.DeleteBuffer(_vertexBufferObject_sruEixos);
      GL.DeleteVertexArray(_vertexArrayObject_sruEixos);

      GL.DeleteProgram(_shaderBranca.Handle);
      GL.DeleteProgram(_shaderVermelha.Handle);
      GL.DeleteProgram(_shaderVerde.Handle);
      GL.DeleteProgram(_shaderAzul.Handle);
      GL.DeleteProgram(_shaderAmarela.Handle);
      foreach (Shader shader in _shaderIluminacao)
        GL.DeleteProgram(shader.Handle);

      GL.DeleteTexture(_texturaEquipe.Handle);
      GL.DeleteTexture(_texturaEspecular.Handle);

      base.OnUnload();
    }

    private static void ImprimirVersoesOpenGLShader()
    {
#if CG_OpenGL && !CG_DirectX
      Console.WriteLine("__ Versões OpenGL/Shader: _______");
      Console.WriteLine("OpenGL: " + GL.GetString(StringName.Version));
      Console.WriteLine("GLSL: " + GL.GetString(StringName.ShadingLanguageVersion));
      Console.WriteLine("Vertex Shader: " + LerVersaoShader("Shaders/shader.vert"));
      Console.WriteLine("Fragment Shader: " + LerVersaoShader("Shaders/shaderBranca.frag"));
      Console.WriteLine("__________________________________ \n");
#endif
    }

    private static string LerVersaoShader(string caminhoShader)
    {
      if (!File.Exists(caminhoShader))
        return "arquivo não encontrado: " + caminhoShader;

      foreach (string linha in File.ReadLines(caminhoShader))
      {
        string linhaTratada = linha.Trim();
        if (linhaTratada.StartsWith("#version", StringComparison.Ordinal))
          return linhaTratada;
      }

      return "sem diretiva #version em " + caminhoShader;
    }

#if CG_Gizmo
    private void Gizmo_Sru3D()
    {
#if CG_OpenGL && !CG_DirectX
      var model = Matrix4.Identity;
      GL.BindVertexArray(_vertexArrayObject_sruEixos);
      // EixoX
      _shaderVermelha.SetMatrix4("model", model);
      _shaderVermelha.SetMatrix4("view", _camera.GetViewMatrix());
      _shaderVermelha.SetMatrix4("projection", _camera.GetProjectionMatrix());
      _shaderVermelha.Use();
      GL.DrawArrays(PrimitiveType.Lines, 0, 2);
      // EixoY
      _shaderVerde.SetMatrix4("model", model);
      _shaderVerde.SetMatrix4("view", _camera.GetViewMatrix());
      _shaderVerde.SetMatrix4("projection", _camera.GetProjectionMatrix());
      _shaderVerde.Use();
      GL.DrawArrays(PrimitiveType.Lines, 2, 2);
      // EixoZ
      _shaderAzul.SetMatrix4("model", model);
      _shaderAzul.SetMatrix4("view", _camera.GetViewMatrix());
      _shaderAzul.SetMatrix4("projection", _camera.GetProjectionMatrix());
      _shaderAzul.Use();
      GL.DrawArrays(PrimitiveType.Lines, 4, 2);
#elif CG_DirectX && !CG_OpenGL
      Console.WriteLine(" .. Coloque aqui o seu código em DirectX");
#elif (CG_DirectX && CG_OpenGL) || (!CG_DirectX && !CG_OpenGL)
      Console.WriteLine(" .. ERRO de Render - escolha OpenGL ou DirectX !!");
#endif
    }
#endif

  }
}
