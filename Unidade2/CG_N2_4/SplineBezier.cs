using CG_Biblioteca;
using OpenTK.Graphics.OpenGL4;
using System.Collections.Generic;

namespace gcgcg
{
  // Spline de Bézier cúbica (4 pontos de controle), desenhada como uma LineStrip amarela.
  // Ela é "dona" (pai no grafo de cena) dos objetos de apoio:
  //  - 4 Ponto: os pontos de controle (o selecionado fica vermelho);
  //  - 1 Poligono: o poliedro de controle (LineStrip ciano ligando os pontos de controle).
  internal class SplineBezier : Objeto
  {
    private int ptoSelecionado = 0;     // índice do ponto de controle selecionado
    private char rotuloAtual;           // rótulo usado para criar os objetos filhos

    // Máximo e valor atual de segmentos da curva (o enunciado/especificação usa 10).
    // Com N segmentos a curva tem N+1 pontos calculados.
    private readonly int splineQtdPtoMax = 10;
    private int splineQtdPto = 10;

    // Pontos de controle: P0 começa selecionado no canto inferior direito e o
    // espaço avança no sentido anti-horário (igual ao executável de referência).
    private readonly List<Ponto4D> pontosControle =
    [
      new Ponto4D( 0.5, -0.5),
      new Ponto4D( 0.5,  0.5),
      new Ponto4D(-0.5,  0.5),
      new Ponto4D(-0.5, -0.5)
    ];

    private readonly List<Ponto> pontosControleObj = [];
    private Poligono poliedroControle;

    // Pesos de Bézier: pesos[i][k] é quanto o ponto de controle k "puxa" o i-ésimo ponto da curva.
    private double[,] pesos;

    private readonly Shader _shaderBranca = new("Shaders/shader.vert", "Shaders/shaderBranca.frag");
    private readonly Shader _shaderVermelha = new("Shaders/shader.vert", "Shaders/shaderVermelha.frag");

    public SplineBezier(Objeto _paiRef, ref char _rotulo) : base(_paiRef, ref _rotulo)
    {
      PrimitivaTipo = PrimitiveType.LineStrip;
      PrimitivaTamanho = 1;
      ShaderObjeto = new Shader("Shaders/shader.vert", "Shaders/shaderAmarela.frag");

      rotuloAtual = _rotulo;
      PontosControle();
      PoliedroControle();
      // Devolve o último rótulo usado para o Mundo não repetir rótulos.
      _rotulo = rotuloAtual;

      BezierMatrizPeso();
      Atualizar();
    }

    // Muda a quantidade de segmentos da curva ("+" e ","), limitando entre 1 e o máximo.
    public void SplineQtdPto(int inc)
    {
      int novo = splineQtdPto + inc;
      if (novo < 1 || novo > splineQtdPtoMax)
        return;

      splineQtdPto = novo;
      // Os pesos dependem de quantos valores de t existem, então precisam ser recalculados.
      BezierMatrizPeso();
      Atualizar();
    }

    // Pré-calcula os pesos (polinômios de Bernstein) para cada t da curva.
    // Bézier cúbica: P(t) = (1-t)³P0 + 3t(1-t)²P1 + 3t²(1-t)P2 + t³P3, com t de 0 a 1.
    // Os pesos só dependem de t (não dos pontos), por isso ficam guardados e só
    // são recalculados quando muda a quantidade de pontos. Mover um ponto de
    // controle não precisa recalcular os pesos, só a soma ponderada.
    private void BezierMatrizPeso()
    {
      pesos = new double[splineQtdPto + 1, 4];
      for (int i = 0; i <= splineQtdPto; i++)
      {
        double t = (double)i / splineQtdPto;  // t vai de 0 até 1 em passos iguais
        double u = 1 - t;
        pesos[i, 0] = u * u * u;
        pesos[i, 1] = 3 * t * u * u;
        pesos[i, 2] = 3 * t * t * u;
        pesos[i, 3] = t * t * t;
      }
    }

    // Cria os objetos Ponto dos pontos de controle como filhos da spline.
    private void PontosControle()
    {
      for (int k = 0; k < pontosControle.Count; k++)
      {
        Ponto ponto = new(this, ref rotuloAtual, pontosControle[k])
        {
          ShaderObjeto = (k == ptoSelecionado) ? _shaderVermelha : _shaderBranca
        };
        pontosControleObj.Add(ponto);
      }
    }

    // Cria o poliedro de controle: uma LineStrip ciano passando pelos 4 pontos de controle.
    private void PoliedroControle()
    {
      // Passo uma cópia da lista porque o Poligono guarda a referência da lista recebida.
      poliedroControle = new Poligono(this, ref rotuloAtual, [.. pontosControle])
      {
        PrimitivaTipo = PrimitiveType.LineStrip,
        ShaderObjeto = new Shader("Shaders/shader.vert", "Shaders/shaderCiano.frag")
      };
    }

    // Recalcula os pontos da curva: cada ponto é a soma ponderada dos pontos de controle.
    public void Atualizar()
    {
      base.pontosLista.Clear();
      for (int i = 0; i <= splineQtdPto; i++)
      {
        double x = 0, y = 0;
        for (int k = 0; k < 4; k++)
        {
          x += pesos[i, k] * pontosControle[k].X;
          y += pesos[i, k] * pontosControle[k].Y;
        }
        base.pontosLista.Add(new Ponto4D(x, y));
      }
      base.ObjetoAtualizar();  // manda a curva nova para a GPU e recalcula a BBox
    }

    // proximo = true  -> seleciona o próximo ponto de controle (espaço);
    // proximo = false -> soma ptoInc no ponto selecionado (C/B/E/D).
    public void AtualizarSpline(Ponto4D ptoInc, bool proximo)
    {
      if (proximo)
      {
        pontosControleObj[ptoSelecionado].ShaderObjeto = _shaderBranca;
        ptoSelecionado = (ptoSelecionado + 1) % pontosControle.Count;  // volta para o P0 depois do P3
        pontosControleObj[ptoSelecionado].ShaderObjeto = _shaderVermelha;
        return;
      }

      // Novo ponto de controle (crio outro Ponto4D para não mexer em referência compartilhada).
      Ponto4D novo = pontosControle[ptoSelecionado] + ptoInc;
      pontosControle[ptoSelecionado] = novo;

      // Atualiza os três desenhos que dependem desse ponto: o Ponto, o poliedro e a curva.
      pontosControleObj[ptoSelecionado].PontosAlterar(novo, 0);
      poliedroControle.PontosAlterar(novo, ptoSelecionado);
      Atualizar();
    }

#if CG_DEBUG
    public override string ToString()
    {
      System.Console.WriteLine("__________________________________ \n");
      string retorno;
      retorno = "__ Objeto SplineBezier _ Tipo: " + PrimitivaTipo + " _ Tamanho: " + PrimitivaTamanho + "\n";
      retorno += "__ Ponto selecionado: P" + ptoSelecionado + " _ Qtd. segmentos: " + splineQtdPto + "\n";
      retorno += base.ImprimeToString();
      return retorno;
    }
#endif

  }
}
