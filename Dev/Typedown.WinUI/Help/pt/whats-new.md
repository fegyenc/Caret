# Novidades do Caret

As principais mudanças, das mais recentes às mais antigas. Cada recurso tem seu próprio tópico neste menu; esta página só diz onde olhar.

## Versão 2.14: PDFs científicos lidos melhor

- Converter um artigo científico, ou outro PDF com fórmulas e gráficos, dá um Markdown mais limpo, com regras neste computador: subscritos e sobrescritos ficam na frase (`T_LLM`, `K^xy`); uma fórmula em destaque fica numa linha (`∑_{i=1}^{n}`, uma fração como `1/N`); um gráfico ou um diagrama desenhado no PDF vira um só marcador com a legenda, `[Figure 2: ...]`, em vez dos rótulos soltos e dos valores dos eixos. Veja *Converter documentos e e-mails*.
- As notas de rodapé não caem mais no meio de uma frase, o cabeçalho no alto de cada página é omitido, cada entrada sob Referências é um item de lista, os títulos de tabela sobre um grupo de colunas são escritos sobre cada coluna e cada autor da primeira página é um item de lista.
- As exportações para Word e .zip e a coleta das imagens de uma nota não leem mais uma imagem de outro computador (um caminho de rede que a nota nomeia), o que fazia o Windows enviar a ele o seu login. Uma imagem numa unidade de rede mapeada continua sendo lida.

## Versão 2.13: mais seguro com notas e arquivos de outras pessoas

- As **imagens da internet** de uma nota esperam a sua decisão: uma barra sobre a nota oferece **Carregar imagens** (esta nota) ou **Sempre carregar**, porque carregá-las avisa o site delas de que a nota foi aberta. *Configurações* > **Imagens da internet**: Perguntar (o padrão), Sempre carregar ou Nunca carregar. Veja *Primeiros passos com o Caret*.
- Uma nota ou um arquivo XML não pode mais fazer o Windows se conectar a outro computador (uma imagem, um link ou um esquema numa pasta de rede que ele nomeie), e o editor fica na página do Caret: um botão no HTML de uma nota não pode mais levá-lo a um site.
- Um link de uma nota não abre mais os formatos antigos do Office .doc, .xls e .ppt, que podem conter macros: o arquivo é mostrado no Explorador de Arquivos.
- Corrigido: uma nota com uma imagem no HTML podia abrir em branco. Uma imagem do seu computador dentro do HTML de uma nota agora aparece.
- **Adicionar comentário** com as marcas de revisão ocultas pergunta se deve mostrá-las e depois espera que o editor as desenhe (até dois segundos) em vez de uma pausa curta fixa; assim um computador lento não perde mais a sua seleção.

## Versão 2.12: notas do e-mail, a lista da autoridade fiscal, selos de CFDI

- *Faturas em uma só tabela* também lê os arquivos ZIP e os e-mails salvos (.eml, .msg) da pasta, e o que há dentro deles (um ZIP anexado a um e-mail, um e-mail encaminhado): cada nota é uma linha, a coluna Arquivo diz de onde veio (`email.eml › nota.xml`) e o mesmo anexo repetido em uma conversa é contado uma vez. Nada é descompactado no disco.
- **Comparar com a lista da autoridade fiscal...** (no mesmo cartão) compara a pasta com a lista do período: os metadados do SAT, a lista do portal da DIAN, o Registro de Compras y Ventas do SII ou qualquer lista com uma coluna de códigos únicos. A tabela diz quais notas da lista não têm XML, quais estão canceladas ou rejeitadas segundo a lista (fora dos totais) e quais arquivos XML não estão na lista; a pasta de trabalho do Excel ganha uma planilha com todas as constatações. Só o período e a empresa da lista são comparados.
- México: uma fatura PPD (paga depois) diz o que pagaram os complementos de pagamento da pasta: nada, uma parte com o saldo, ou tudo.
- México: a faixa sob o código de um CFDI 4.0 ou 3.3 verifica o selo com as regras do próprio SAT para a cadena original: “Selo válido” com quem selou, ou “Alterado depois da selagem”. Um CFDI selado pergunta antes de ser salvo. *Faturas em uma só tabela* tem uma coluna Assinatura.
- Se um salvamento não puder ser gravado, agora o Caret avisa, com o motivo do Windows, e a nota continua aberta. Quando o acesso controlado a pastas da Segurança do Windows protege a pasta, a mensagem diz onde permitir o Caret.

## Versão 2.11: assinaturas, tabelas para o Excel, caixas de destaque

- A faixa sob o código de uma nota fiscal eletrônica verifica a assinatura digital, no seu computador: válida, com quem assinou, ou alterada depois da assinatura; num documento do Brasil diz também se quem assinou é a empresa emitente. O nome e o CNPJ são o que diz o certificado: não se verifica se ele foi revogado nem se vem de uma autoridade reconhecida (ICP-Brasil). Veja *Converter para Markdown*.
- A reforma tributária (IBS, CBS e o imposto seletivo) na versão legível da NF-e, NFS-e e CT-e, e o novo leiaute da NFS-e Nacional; o documento soporte, os documentos equivalentes e os eventos do comprador da Colômbia.
- **Arquivo** > **Exportar** > **Tabelas (Excel, CSV)** salva as tabelas de uma nota: uma pasta de trabalho do Excel com uma planilha por tabela e os números como números, ou a tabela do cursor em CSV.
- **Parágrafo** > **Caixa de destaque** transforma um parágrafo numa caixa colorida (uma nota, uma dica, algo importante, um aviso ou um cuidado), no editor, na visualização e em todas as exportações, inclusive o Word.
- **Editar** > **Copiar como figura de texto** copia a tabela sob o cursor desenhada com linhas, ou seus números como um gráfico de barras, em texto simples para um e-mail ou um chat.
- A primeira abertura mostra o **Início**, com um cartão para as notas fiscais eletrônicas. Se o editor não puder iniciar (falta o WebView2 no computador), o Caret avisa e oferece o download da Microsoft.

## Versão 2.10: digitalizados, capturas de tela e uma barra lateral mais clara

- **Editar** > **Colar texto de uma imagem (OCR)** lê uma captura de tela ou uma imagem da área de transferência (Win+Shift+S faz uma) com o OCR do Windows, no seu computador, e cola o texto onde está o cursor. Sem nenhum documento na tela, o texto abre como uma nota nova; se você mudar de documento enquanto a imagem é lida, o texto é copiado para a área de transferência.
- Na página **Documentos e digitalizados**, ative **Ler também as imagens das pastas (OCR)** e uma pasta que você escolhe ou solta entrega ao OCR as imagens dela (PNG, JPG, BMP, TIFF) além dos documentos. No início fica desativado, e uma pasta com 30 imagens ou mais pergunta antes de começar. As opções de OCR agora vêm primeiro na página, e a linha abaixo da área de soltar cita os digitalizados e as imagens.
- A barra lateral tem três grupos: **Converter** (**Documentos e digitalizados**, que se chamava *Converter para Markdown*, **E-mails do Outlook** e **Faturas em uma só tabela**), **Este documento** (**Revisão**, **Marcas de fala** e, para um arquivo XML, **Ferramentas de XML**) e **Biblioteca**. **Ocultar dados pessoais...** também está no painel **Revisão**, e o cartão de baixo mostra uma dica.

## Versão 2.9: Brasil e Portugal, ferramentas de XML, digitalizados

- Mais documentos eletrônicos em palavras claras: a NFS-e nacional do Brasil (nota de serviço), o CT-e (documento de transporte) e o MDF-e (manifesto), com seus eventos, e o arquivo de auditoria SAF-T (PT) de Portugal, com conferência de totais e impostos. Uma pasta de faturas (*Faturas em uma só tabela*) pode misturá-los: um CT-e substituído por um CT-e de substituição é listado, mas não somado aos totais. Veja o tópico *Converter em Markdown*.
- Arquivos XML: a estrutura na lista *Estrutura de tópicos* e no mapa do documento; um trecho de XML com vários elementos lado a lado é lido e formatado como fragmento; **Editar** > **Colar como XML** põe a área de transferência na nota como bloco de código e a abre como documento XML; um clique num valor da versão legível o seleciona no código.
- **Editar** > **Ocultar dados pessoais...** oculta endereços de e-mail, telefones, IBANs, números de cartão, números de documentos e os nomes que você listar, em qualquer nota ou arquivo XML: numa cópia ou na própria nota (um Desfazer a traz de volta).
- PDF: converta só algumas páginas (a caixa *Páginas do PDF* da página Converter); leia digitalizados e fotos de páginas com o OCR do Windows, no seu PC; e acrescente marca d'água, cabeçalho, rodapé e números de página ao exportar (**Arquivo** > **Exportar** > **PDF...**).

## Versão 2.7: arquivos XML, em palavras claras

- Leia um arquivo XML como um documento. Abra-o, solte-o na janela ou escolha-o na página Converter. O Caret conhece as faturas eletrônicas da Colômbia (DIAN), do México (CFDI), do Brasil (NF-e e NFC-e), do Peru (SUNAT) e do Chile (DTE) e outras faturas UBL, e explica seus códigos em palavras (em português, inglês ou espanhol). Qualquer outro XML vira um esboço. Veja o tópico *Converter para Markdown*.
- Uma pasta de faturas como uma única tabela (página Converter, *Faturas em uma só tabela*): Excel, CSV ou Markdown, com as notas de crédito subtraídas e as duplicatas contadas uma vez.
- Edite arquivos XML. Eles abrem como código, com a versão legível ao lado. Uma faixa diz em palavras claras se o XML está bem formado e onde não está; **Editar** > **Formatar XML** arruma só os espaços em branco; **Editar** > **Validar com um esquema...** compara o arquivo com um XSD. O arquivo é salvo como foi escrito. Veja *Editar arquivos XML* no mesmo tópico.
- **Ir para o arquivo** (`Ctrl+K`) lista os arquivos XML, e o Windows oferece o Caret em *Abrir com* para arquivos .xml, .xsd, .xsl e .xslt.
- As imagens viajam com a nota: **Arquivo** > **Exportar** > **Markdown com imagens (.zip)...**, reúna as imagens ao lado da nota e **Parágrafo** > **Gráfico a partir da tabela...**

## Versão 2.6: a janela vem até você

- **Paleta de comandos** (`Ctrl+Shift+P`, **Exibir** > **Paleta de comandos**): digite algumas letras do que você quer fazer, um comando, uma configuração ou uma nota, e pressione Enter.
- **Painel de inspeção** (`Ctrl+Shift+I`, **Exibir** > **Painel de inspeção**): uma coluna ao lado da nota com seu esboço, suas marcas de revisão, o tempo da apresentação, todas as ocorrências da busca e o **Histórico** da nota, as versões salvas anteriores que você pode comparar e restaurar. As cópias das notas salvas ficam no seu PC.
- **Mapa do documento** (**Exibir** > **Mapa do documento**): uma faixa fina na borda direita que mostra onde você está na nota e onde estão os títulos, os comentários e as alterações.
- Uma barra de status que diz o que importa: quando o arquivo foi salvo, palavras e tempo de leitura, a seleção, as marcas de revisão. Um segmento sem nada a dizer não aparece.
- Uma barra pequena sobre as palavras selecionadas, com os formatos mais usados e um botão que faz **Copiar como texto do WhatsApp**.
- Solte arquivos em qualquer lugar da janela (Word, PDF, Excel, PowerPoint, CSV, e-mails ou uma pasta) para convertê-los em Markdown. Uma bandeja mostra os trabalhos, com Abrir, Mostrar na pasta, Comparar e Tentar novamente.
- Cartões de aparência (**Configurações** > **Aparência**): veja o esquema de cores em uma prévia ao vivo, encontre o que você mudou e volte ao esquema com um clique.
- Teclado primeiro: pressione `Alt` para ver qual tecla leva a cada botão, e `Ctrl+Shift+/` para a lista de todos os atalhos (**Atalhos de teclado** no menu Ajuda).
- Início como página de trabalho: os arquivos em que você trabalhava, o que você pode começar e suas pastas, em três colunas.
- Correções: as cores de toda a janela acompanham na hora uma mudança de tema, e as dicas de tecla somem quando a janela rola.

## Versão 2.5: envie como arquivo do Word

**Arquivo** > **Exportar** > **Documento do Word (.docx)** escreve um arquivo do Word de verdade no seu PC, com títulos, listas, tabelas, imagens, notas de rodapé, sumário, alterações controladas e comentários. O Word não precisa estar instalado. Veja o tópico *Exportar para o Word*.

## Versão 2.0: escreva, controle as alterações, fale

- Controle de alterações enquanto você edita (**Revisão**), comentários, aceitar ou rejeitar, e comparar um arquivo com uma versão anterior.
- **Marcas de fala** e **teleprompter** para suas apresentações, com relógio e ensaio.
- Verificador ortográfico, **Copiar como texto do WhatsApp**, um menu Ajuda, e português do Brasil, polonês e espanhol de todos os países de língua espanhola.

## Versão 1.6: arquivos a partir do Explorador

Clique com o botão direito em Converter para Markdown no Explorador de Arquivos, uma guia pode ser solta em outra janela do Caret, um menu de contexto no editor e uma conversão muito melhor de arquivos reais de PDF, Word, Excel, PowerPoint e e-mail.

## Versão 1.5

Uma guia pode ser arrastada para a própria janela, e a barra lateral rola e se recolhe. O mascaramento de dados pessoais nos e-mails também encontra os nomes nas saudações e nas despedidas.

## Versão 1.4: guias e um visual novo

Vários documentos em uma janela, uma página de Configurações, esquemas de cores, layouts e melhor contraste.

## Versão 1.3: e-mails do Outlook

Os **E-mails do Outlook** viram Markdown limpo, um arquivo para uma conversa inteira, com os dados pessoais mascarados se você quiser.

## Versão 1.2: Converter para Markdown

**Converter para Markdown** lê arquivos do Word, PDF, Excel e PowerPoint, o francês e o espanhol foram adicionados, e as letras acentuadas saem certas em arquivos que não são UTF-8.

## Versão 1.0

O próprio editor: um editor de Markdown que mostra o texto como ele vai ficar, com tabelas, links e imagens, favoritos e arquivos recentes, e nada é enviado para lugar nenhum.
