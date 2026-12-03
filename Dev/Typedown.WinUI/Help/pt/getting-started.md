# Primeiros passos com o Caret

O Caret é um editor de Markdown tranquilo para Windows. Ele também transforma e-mails do Word, Excel, PowerPoint, PDF e Outlook em Markdown limpo. Tudo acontece no seu PC: sem conta, sem nuvem, sem IA.

## Escrever

- **Nova nota** (no alto da barra lateral) inicia uma nota. Os botões **Visual**, **Código** e **Dividido** (no canto superior direito) alternam entre uma página formatada, o Markdown puro e os dois lado a lado.
- Vários documentos abrem como *guias*. `Ctrl+W` fecha uma, `Ctrl+Tab` alterna entre elas e `Ctrl+K` salta para qualquer arquivo da sua pasta.
- **Parágrafo > Caixa de destaque** transforma o parágrafo do cursor numa caixa colorida: uma nota, uma dica, algo importante, um aviso ou um cuidado (também no menu do clique direito). É escrita como no GitHub (`> [!NOTE]` na primeira linha de uma citação), por isso o arquivo continua Markdown simples; a caixa se mantém na pré-visualização e em PDF, HTML e Word.
- **Biblioteca > Modelos** guarda os seus modelos. **Adicionar modelos iniciais** traz um conjunto no idioma da interface: carta, currículo, relatório, ata, discurso e apresentação.
- A ortografia é verificada pelo corretor do próprio Windows, off-line. Clique com o botão direito em uma palavra sublinhada para ver sugestões.
- Seu trabalho é salvo conforme você avança (Configurações > Geral > Salvamento automático) e recuperado após uma falha.
- As **imagens da internet** de uma nota só são carregadas quando você decide: uma barra sobre a nota oferece **Carregar imagens** (para essa nota) ou **Sempre carregar**. Carregar uma imagem avisa o site dela de que a nota foi aberta, e de onde; enquanto não forem carregadas, uma nota que alguém envia não pode revelar quando você a lê. *Configurações* > **Imagens da internet**: Perguntar (o padrão), Sempre carregar ou Nunca carregar. As imagens do seu PC aparecem sempre.
- Onde está o arquivo? Clique com o botão direito em um arquivo em **Recentes**, em **Favoritos** ou na página inicial, ou use o menu **Arquivo** para o arquivo aberto: **Mostrar no Explorador de Arquivos** abre a pasta dele com o arquivo selecionado, e **Copiar como caminho** e **Copiar o link do arquivo** copiam onde ele está.

## Converter

**Documentos e digitalizados** (barra lateral) transforma arquivos Word, Excel, PowerPoint, PDF e CSV em Markdown, e **E-mails do Outlook** transforma uma conversa de e-mail inteira em um único arquivo limpo. Veja o tópico *Converter documentos e e-mails*.

## Revisar e falar

- **Revisão** adiciona comentários, compara duas versões de um arquivo e permite aceitar ou rejeitar cada alteração. Veja *Revisão: comentários e alterações*.
- **Marcas de fala** ajudam a preparar uma apresentação oral: pausas, ritmo, ênfase, tempo e um teleprompter. Veja *Marcas de fala*.

## Compartilhar

**Arquivo** > **Exportar** escreve HTML, PDF e texto simples, e um **Documento do Word (.docx)** de verdade com títulos, listas, tabelas, imagens, notas de rodapé, equações, e os comentários e alterações controladas de uma revisão. Veja *Exportar para o Word*. **Markdown com imagens (.zip)** coloca a nota e suas imagens em um só zip, com os links das imagens tornados relativos na cópia, para que você possa enviá-lo a alguém e as imagens vão junto (o Windows abre um zip sem nenhum programa extra). As imagens da web (links http) não são copiadas: quem receber o zip precisa estar online para vê-las. A nota e o arquivo dela não mudam. **Tabelas (Excel, CSV)** salva as tabelas da nota: uma pasta de trabalho do Excel recebe todas, uma planilha cada com o nome do título acima dela, com os números como números (1.234,50 ou 12 %) e os códigos como texto (um CNPJ, uma chave de acesso, 007); um arquivo CSV recebe a tabela do cursor. **Reunir as imagens ao lado desta nota** (menu Arquivo) vai um passo além para uma nota que você vai guardar: copia as imagens para as quais a nota aponta, vindas de outros lugares, para uma pasta images ao lado dela e torna os links relativos (Ctrl+Z devolve os links antigos, mas os arquivos copiados ficam na pasta images), de modo que uma cópia da pasta da nota fique completa. As instalações novas já colam as imagens ao lado da nota; veja *Configurações*.

Nas opções do PDF você pode acrescentar uma marca d'água (RASCUNHO, CONFIDENCIAL ou o texto que digitar), um texto de cabeçalho, um texto de rodapé e números de página (1 / 3). Eles são impressos em cada página e são colocados só para a exportação: a nota não muda. Um cabeçalho, um rodapé ou números de página próprios tomam o lugar do cabeçalho e do rodapé do navegador (data, título e endereço).

**Editar** > **Copiar como figura de texto** coloca na área de transferência a tabela do cursor desenhada com linhas (**Tabela**), ou os números dela, ou os de uma lista como “Maçãs: 12”, como barras desenhadas com blocos (**Gráfico de barras**). Serve para um e-mail, um chat ou um chamado, onde uma tabela de Markdown ou uma imagem não cabe; ela se alinha em uma fonte de largura fixa e no Outlook e no Word. A nota não muda.

## Onde ficam as coisas

- **Configurações** (a engrenagem no canto superior direito, ou `Ctrl+,`): idioma, cores, layout, ortografia, revisão e mais. A caixa de pesquisa encontra uma configuração pelo nome.
- **Ajuda** (este menu) traz estes tópicos, um link para relatar um problema e a página Sobre.
- O Caret guarda suas próprias configurações e cópias do trabalho não salvo em uma pasta própria. Ele nunca move nem altera seus documentos, a menos que você os salve.

## Algo está errado ou faltando?

Escolha **Ajuda > Relatar um problema**. Isso abre a página do projeto no GitHub, onde você pode descrever o que aconteceu ou pedir algo. O Caret nunca envia nada por conta própria.