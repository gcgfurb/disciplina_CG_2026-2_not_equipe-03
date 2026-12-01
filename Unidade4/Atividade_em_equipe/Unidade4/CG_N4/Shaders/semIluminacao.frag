#version 330 core
// tecla 0: so a textura

struct Material {
    sampler2D diffuse;
};
uniform Material material;

in vec2 TexCoords;
out vec4 FragColor;

void main()
{
    FragColor = texture(material.diffuse, TexCoords);
}
