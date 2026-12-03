# Primeros pasos con Caret

Caret es un editor de Markdown tranquilo para Windows. También convierte documentos de Word, Excel, PowerPoint, PDF y correos de Outlook en Markdown limpio. Todo ocurre en tu PC: sin cuenta, sin nube, sin IA.

## Escribe

- **Nueva nota** (arriba en la barra lateral) inicia una nota. Los botones **Visual**, **Código** y **Dividido** (arriba a la derecha) cambian entre una página con formato, Markdown simple, y ambos lado a lado.
- Varios documentos se abren como *pestañas*. `Ctrl+W` cierra una, `Ctrl+Tab` se mueve entre ellas y `Ctrl+K` salta a cualquier archivo de tu carpeta.
- **Párrafo > Recuadro** convierte el párrafo del cursor en un recuadro de color: una nota, un consejo, algo importante, una advertencia o una precaución (también en el menú del clic derecho). Se escribe como en GitHub (`> [!NOTE]` en la primera línea de una cita), así que el archivo sigue siendo Markdown sencillo; el recuadro se conserva en la vista previa y en PDF, HTML y Word.
- **Biblioteca > Plantillas** guarda tus plantillas. **Agregar plantillas iniciales** trae un conjunto en el idioma de la interfaz: cartas, un currículum, un informe, actas, un discurso y una presentación.
- La ortografía se revisa con el corrector de Windows, sin conexión. Haz clic derecho en una palabra subrayada para ver sugerencias.
- Tu trabajo se guarda sobre la marcha (Configuración > General > Guardado automático) y se recupera después de un fallo.
- Las **imágenes de internet** de una nota no se cargan hasta que lo decidas: una barra sobre la nota ofrece **Cargar imágenes** (para esa nota) o **Cargar siempre**. Cargar una imagen le dice a su sitio web que se abrió la nota, y desde dónde; mientras no se carguen, una nota que te envían no puede avisar de cuándo la lees. *Configuración* > **Imágenes de internet**: Preguntar (lo predeterminado), Cargar siempre o No cargar nunca. Las imágenes de tu PC se muestran siempre.
- ¿Dónde está el archivo? Haz clic derecho en un archivo de **Recientes**, de **Favoritos** o de la página de inicio, o usa el menú **Archivo** para el archivo abierto: **Mostrar en el Explorador de archivos** abre su carpeta con el archivo seleccionado, y **Copiar como ruta de acceso** y **Copiar el vínculo del archivo** copian dónde está.

## Convierte

**Documentos y escaneos** (barra lateral) convierte archivos de Word, Excel, PowerPoint, PDF y CSV en Markdown, y **Correos de Outlook** convierte toda una conversación de correo en un solo archivo limpio. Consulta el tema *Convertir documentos y correos*.

## Revisa y habla

- **Revisión** agrega comentarios, compara dos versiones de un archivo y te permite aceptar o rechazar cada cambio. Consulta *Revisión: comentarios y cambios*.
- **Marcas de discurso** te ayudan a preparar una charla: pausas, ritmo, énfasis, tiempo, un teleprompter. Consulta *Marcas de discurso*.

## Compartir

**Archivo** > **Exportar** escribe HTML, PDF y texto sin formato, y un **Documento de Word (.docx)** de verdad con títulos, listas, tablas, imágenes, notas al pie, ecuaciones, y los comentarios y cambios con seguimiento de una revisión. Mira *Exportar a Word*. **Markdown con imágenes (.zip)** pone la nota y sus imágenes en un solo zip, con los enlaces de las imágenes hechos relativos en la copia, para que puedas enviarlo a alguien y las imágenes vayan con él (Windows abre un zip sin ningún programa adicional). Las imágenes de la web (enlaces http) no se copian: quien reciba el zip necesita conexión a internet para verlas. La nota y su archivo no cambian. **Tablas (Excel, CSV)** guarda las tablas de la nota: un libro de Excel recibe todas, una hoja cada una con el nombre del título que tiene encima, con los números como números (1.234,50 o 12 %) y los códigos como texto (un NIT, una clave de acceso, 007); un archivo CSV recibe la tabla del cursor. **Reunir las imágenes junto a esta nota** (menú Archivo) va un paso más allá para una nota que vas a conservar: copia las imágenes a las que enlaza la nota desde otros lugares a una carpeta images a su lado y hace los enlaces relativos (Ctrl+Z devuelve los enlaces anteriores, pero los archivos copiados se quedan en la carpeta images), de modo que una copia de la carpeta de la nota esté completa. Las instalaciones nuevas ya pegan las imágenes junto a la nota; mira *Configuración*.

En las opciones del PDF puedes añadir una marca de agua (BORRADOR, CONFIDENCIAL o el texto que escribas), un texto de encabezado, un texto de pie de página y números de página (1 / 3). Se imprimen en cada página y se ponen solo para la exportación: la nota no cambia. Un encabezado, un pie o números de página propios ocupan el lugar del encabezado y el pie del navegador (fecha, título y dirección).

**Edición** > **Copiar como figura de texto** pone en el portapapeles la tabla del cursor dibujada con líneas (**Tabla**), o sus números, o los de una lista como «Manzanas: 12», como barras dibujadas con bloques (**Gráfico de barras**). Sirve para un correo, un chat o un ticket, donde no cabe una tabla de Markdown ni una imagen; se alinea con una fuente de ancho fijo y en Outlook y Word. La nota no cambia.

## Dónde está cada cosa

- **Configuración** (el engranaje arriba a la derecha, o `Ctrl+,`): idioma, colores, diseño, ortografía, revisión y más. El cuadro de búsqueda encuentra una opción por su nombre.
- **Ayuda** (este menú) tiene estos temas, un enlace para reportar un problema y la página Acerca de.
- Caret guarda su propia configuración y copias del trabajo sin guardar en su propia carpeta. Nunca mueve ni cambia tus documentos a menos que los guardes.

## ¿Algo falla o falta?

Elige **Ayuda > Reportar un problema**. Se abre la página del proyecto en GitHub, donde puedes describir lo que pasó o pedir algo. Caret nunca envía nada por sí solo.