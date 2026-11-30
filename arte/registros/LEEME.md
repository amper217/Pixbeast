# Registros del arte

Aquí se guarda cómo se generó cada hoja de sprites de `arte\`.

- `*_generacion.json` y `aurodrake_prompts.json`: los prompts que se usaron con el
  generador de imágenes de Codex/ChatGPT (OpenAI), hoja por hoja.
- `aurodrake_instrucciones.txt`: el prompt común y las correcciones que se usaron
  para las hojas de Aurodrake.
- `*_verificacion.json` y `*_verificacion.jsonl`: las revisiones de cada hoja
  (tamaño, celdas, transparencia, paleta) después de normalizarla.

Las rutas que empiezan con `~\.codex\...` eran la carpeta local de imágenes de
quien las generó. No vienen en el repo; solo sirven como referencia.

Estos archivos no los lee Pixbeast: son un historial para rehacer o corregir el arte.
