using CG_Biblioteca;
using OpenTK.Graphics.OpenGL4;

namespace gcgcg
{
  internal class Circulo : Objeto
  {
    // Raio do círculo. Fica guardado para poder recalcular os pontos
    // quando o círculo muda de lugar (usado no exercício 5).
    private readonly double raio;

    // 72 pontos => um ponto a cada 360/72 = 5 graus (pedido no enunciado).
    private const int qtdPontos = 72;

    // Construtor sem deslocamento: círculo centrado na origem do SRU.
    public Circulo(Objeto _paiRef, ref char _rotulo, double _raio) : this(_paiRef, ref _rotulo, _raio, new Ponto4D())
    {

    }

    // Construtor com deslocamento: o centro do círculo fica em ptoDeslocamento.
    public Circulo(Objeto _paiRef, ref char _rotulo, double _raio, Ponto4D ptoDeslocamento) : base(_paiRef, ref _rotulo)
    {
      // Points com tamanho 5, como pede o enunciado do exercício 1.
      PrimitivaTipo = PrimitiveType.Points;
      PrimitivaTamanho = 5;

      raio = _raio;
      Atualizar(ptoDeslocamento);
    }

    // Gera (ou regera) os 72 pontos do perímetro com centro em ptoDeslocamento.
    public void Atualizar(Ponto4D ptoDeslocamento)
    {
      base.pontosLista.Clear();

      double anguloPasso = 360.0 / qtdPontos;
      for (int i = 0; i < qtdPontos; i++)
      {
        // Cálculo do ponto no perímetro: GerarPtosCirculo usa cos(ang) e sin(ang)
        // da classe Matematica (obrigatório pelo enunciado, nada de "circle" do OpenGL).
        // Depois soma o deslocamento para mover o centro do círculo.
        Ponto4D pto = Matematica.GerarPtosCirculo(i * anguloPasso, raio);
        base.pontosLista.Add(pto + ptoDeslocamento);
      }

      // Envia os pontos para a GPU (VBO/VAO) e recalcula a BBox.
      // Adiciono direto na pontosLista e chamo ObjetoAtualizar uma vez só,
      // em vez de PontosAdicionar (que recriaria o buffer a cada ponto).
      base.ObjetoAtualizar();
    }

#if CG_DEBUG
    public override string ToString()
    {
      System.Console.WriteLine("__________________________________ \n");
      string retorno;
      retorno = "__ Objeto Circulo _ Tipo: " + PrimitivaTipo + " _ Tamanho: " + PrimitivaTamanho + "\n";
      retorno += base.ImprimeToString();
      return retorno;
    }
#endif

  }
}
