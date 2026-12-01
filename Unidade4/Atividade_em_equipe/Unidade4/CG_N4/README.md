# CG_N4 - Unidade 4: Câmera sintética, textura e iluminação

Cena com dois cubos: o maior fica parado na origem com uma foto de integrante da equipe em cada face, o menor fica girando em volta dele no eixo Z, no sentido anti-horário. O mouse gira a câmera em volta do cubo maior, sempre olhando para o centro dele, e as teclas de 0 a 6 trocam a iluminação.

## Como rodar

Dentro da pasta `Unidade4/CG_N4`:

```
dotnet run
```

O projeto usa a `CG_Biblioteca` que fica na raiz do repositório, igual ao exemplo do professor.

A textura do cubo maior é `Imagens/equipe.png`, com as 3 fotos dos integrantes lado a lado. Para trocar, é só substituir o arquivo mantendo o nome e a ordem das fotos.

## Teclas

| Tecla | O que faz |
| --- | --- |
| mouse esquerdo + arrastar | gira a câmera em volta do cubo maior |
| rodinha do mouse | aproxima e afasta a câmera |
| 1 | 2-BasicLighting |
| 2 | 4-LightingMaps |
| 3 | 5-LightCasters-DirectionalLights |
| 4 | 5-LightCasters-PointLights |
| 5 | 5-LightCasters-Spotlight (aproximar com a rodinha para ver o círculo da lanterna) |
| 6 | 6-MultipleLights |
| 0 | sem iluminação, só a foto |
| Z | volta a câmera para a posição inicial |
| G / P / H | grafo de cena / dados do cubo menor / ajuda |
| Esc | sair |

O nome da iluminação escolhida aparece no título da janela.

## O que foi feito em cada item

**Ajustes no Cubo.cs**
- O cubo era desenhado com `TriangleFan` usando 24 pontos. O fan liga tudo no primeiro vértice, então as faces saíam tortas. Agora cada face vira 2 triângulos e o cubo é desenhado com `Triangles` (36 vértices).
- Todas as faces ficaram no sentido anti-horário olhando de fora, assim o `CullFace` só some com as faces de trás.
- A face do fundo foi reordenada para a foto não ficar deitada, e a face que estava comentada como "direita" na verdade era a esquerda.
- Cada vértice ganhou normal (para a luz) e coordenada de textura (para a foto).
- O `ToString` estava com `#if CG_Debug`, mas no `.csproj` a diretiva é `CG_DEBUG`, por isso imprimia só `gcgcg.Cubo`.

**Os dois cubos**
- O maior é um `Cubo` sem transformação, então fica na origem com lado 2.
- O menor é outro `Cubo` com escala 0.3.

**Órbita**
- O cubo menor primeiro recebe a escala, depois é transladado 2.2 em X.
- A cada quadro ele recebe uma rotação em Z de 45 graus por segundo vezes o tempo do quadro. Como a rotação é feita em volta da origem, ele gira em volta do cubo maior. Ângulo positivo em Z é o sentido anti-horário.

**Textura**
- A imagem `equipe.png` tem as 3 fotos lado a lado e é carregada com a classe `Texture` da biblioteca, na unidade 0.
- Cada face usa só a parte da imagem com a sua foto: a coordenada de textura horizontal é dividida por 3 e deslocada para a foto escolhida. Faces opostas usam a mesma foto (frente e fundo a 1, direita e esquerda a 2, cima e baixo a 3), assim de qualquer lado aparecem as 3 fotos diferentes.
- Os cantos de cada face vão de baixo à esquerda até cima à direita, por isso a foto aparece em pé.
- Um mapa especular (`equipe_especular.png`) fica na unidade 1 e é usado a partir da tecla 2: a moldura em volta de cada foto é clara e brilha, as fotos são escuras e quase não brilham.

**Iluminação**
- Cada tecla usa um shader `.frag` adaptado do LearnOpenTK (pasta `Shaders`). A diferença é que a cor do objeto vem da foto.
- Os comentários dos shaders estão sem acento de propósito: no Windows, um shader com acento chega cortado na placa de vídeo e dá erro de compilação.
- Os valores são os mesmos dos exemplos, mas as posições das luzes foram multiplicadas por 2, porque lá o cubo tem lado 1 e aqui tem lado 2. Pelo mesmo motivo a atenuação usa 1, 0.045 e 0.0075 em vez de 1, 0.09 e 0.032.
- Os dois cubos recebem a mesma iluminação.
- Sobre o `GL.Enable`: a cena liga `DepthTest` e `CullFace`. Não tem `GL.Enable(Texture2D)` nem `GL.Enable(Lighting)` porque isso era do OpenGL antigo. No OpenGL 3.3 com shader, a textura e a luz são calculadas dentro dos shaders.

**Câmera com o mouse**
- A posição da câmera fica numa esfera em volta da origem, com raio, ângulo horizontal e ângulo vertical.
- Arrastar o mouse muda os dois ângulos, a rodinha muda o raio, e a câmera sempre é apontada para o centro do cubo maior.
- O ângulo vertical para em 85 graus para a câmera não virar de cabeça para baixo.

## Mudança na CG_Biblioteca

No `Objeto.cs` foi criado um método `AtributosAdicionar()` vazio, que é chamado logo depois de criar o VAO no `ObjetoAtualizar()`. O `Cubo` sobrescreve esse método para colocar a normal e a textura no mesmo VAO. Se a `CG_Biblioteca` de vocês estiver diferente da do professor, é só copiar essas linhas:

```csharp
      GL.VertexAttribPointer(0, 3, VertexAttribPointerType.Float, false, 3 * sizeof(float), 0);
      GL.EnableVertexAttribArray(0);

      // Unidade 4: atributos extras da subclasse (antes da BBox, que liga outro VAO)
      AtributosAdicionar();
```

e, fora do método:

```csharp
    // Unidade 4: por padrão só tem a posição
    protected virtual void AtributosAdicionar() { }
```
