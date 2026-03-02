# 🎥 Câmera em 3ª Pessoa com Lock-On (Unity / C#)

Este repositório contém um exemplo prático de um script de **Câmera em 3ª pessoa** desenvolvido por mim na Unity usando C#. 

O objetivo deste código foi criar uma movimentação suave, lidar com a física de colisão da câmera com o cenário e implementar um sistema avançado de "Lock-On" (travar a mira em inimigos), comum em jogos de ação.

### 🎮 Demonstração do Código em Ação:

![Adobe Express - Video Curto do Jogo](https://github.com/user-attachments/assets/bc1e327d-a978-4938-972f-c3c7a875bc86)

### 💡 Principais Desafios e Aprendizados:
* **Matemática 3D:** Uso de `Vector3` e `Quaternion` para calcular ângulos e rotações exatas.
* **Física e Colisão:** Implementação de `Physics.SphereCast` para garantir que a câmera não atravesse paredes.
* **Arquitetura de Código:** Organização limpa utilizando `namespaces`, `[Headers]` e variáveis serializadas para facilitar a edição por Game Designers dentro do Inspector da Unity.

---
*Criado por Elias Borges - Focado em entregar código limpo, lógico e eficiente.*
