using CG_Biblioteca;
using OpenTK.Graphics.OpenGL4;

namespace gcgcg
{
  // O Sr. Palito é um segmento de reta (Lines com 2 pontos), igual à SegReta,
  // mas em vez de guardar os dois pontos "soltos" ele pensa como o raio de uma
  // circunferência: tem o pé (centro), o raio (tamanho) e o ângulo (inclinação).
  // A cabeça é sempre calculada a partir desses três valores.
  internal class SrPalito : Objeto
  {
    private double angulo = 45;  // ângulo inicial pedido no enunciado (graus)
    private double raio = 0.5;   // raio inicial pedido no enunciado

    private Ponto4D ptoPe = new();      // nasce com os pés na origem
    private Ponto4D ptoCabeca = new();  // calculada em Atualizar()

    public SrPalito(Objeto _paiRef, ref char _rotulo) : base(_paiRef, ref _rotulo)
    {
      PrimitivaTipo = PrimitiveType.Lines;
      PrimitivaTamanho = 1;

      // Dois vértices (pé e cabeça). Começam na origem e Atualizar() já corrige a cabeça.
      base.PontosAdicionar(ptoPe);
      base.PontosAdicionar(ptoCabeca);
      Atualizar();
    }

    // Recalcula a cabeça e manda os dois pontos novos para a GPU.
    public void Atualizar()
    {
      // Cabeça = pé + ponto no perímetro de um círculo de centro na origem.
      // GerarPtosCirculo faz raio*cos(ang) e raio*sin(ang); somar o pé desloca o
      // "centro do círculo" para onde o Sr. Palito está.
      ptoCabeca = Matematica.GerarPtosCirculo(angulo, raio) + ptoPe;

      base.pontosLista[0] = ptoPe;
      base.pontosLista[1] = ptoCabeca;
      base.ObjetoAtualizar();
    }

    // Q/W: anda para os lados. Só o X do pé muda; a cabeça vai junto porque é
    // recalculada a partir do pé (o Sr. Palito anda inteiro, não estica).
    public void AtualizarPe(double peInc)
    {
      ptoPe = new Ponto4D(ptoPe.X + peInc, ptoPe.Y);
      Atualizar();
    }

    // A/S: muda o tamanho (o raio da circunferência).
    public void AtualizarRaio(double raioInc)
    {
      raio += raioInc;
      Atualizar();
    }

    // Z/X: gira em volta do pé (muda o ângulo).
    public void AtualizarAngulo(double anguloInc)
    {
      angulo += anguloInc;
      Atualizar();
    }

#if CG_DEBUG
    public override string ToString()
    {
      System.Console.WriteLine("__________________________________ \n");
      string retorno;
      retorno = "__ Objeto SrPalito _ Tipo: " + PrimitivaTipo + " _ Tamanho: " + PrimitivaTamanho + "\n";
      retorno += "__ Raio: " + raio + " _ Angulo: " + angulo + "\n";
      retorno += base.ImprimeToString();
      return retorno;
    }
#endif

  }
}
