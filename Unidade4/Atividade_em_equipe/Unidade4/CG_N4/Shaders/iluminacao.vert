#version 330 core
// vertex shader das telas com textura (LearnOpenTK)
// sem acento: no Windows o shader com acento da erro

layout(location = 0) in vec3 aPosition;
layout(location = 1) in vec3 aNormal;
layout(location = 2) in vec2 aTexCoords;

uniform mat4 model;
uniform mat4 view;
uniform mat4 projection;

out vec3 Normal;
out vec3 FragPos;
out vec2 TexCoords;

void main(void)
{
    gl_Position = vec4(aPosition, 1.0) * model * view * projection;
    // posicao no SRU para o calculo da luz
    FragPos = vec3(vec4(aPosition, 1.0) * model);
    // normal transformada pela matriz normal
    Normal = aNormal * mat3(transpose(inverse(model)));
    TexCoords = aTexCoords;
}
