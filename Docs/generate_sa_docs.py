# -*- coding: utf-8 -*-
from reportlab.lib.pagesizes import letter
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.enums import TA_CENTER, TA_JUSTIFY
from reportlab.lib import colors
from reportlab.lib.units import inch
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak, ListFlowable, ListItem, KeepTogether
from reportlab.lib.enums import TA_LEFT
import datetime

styles = getSampleStyleSheet()
styles.add(ParagraphStyle(name='DocTitle', parent=styles['Title'], fontSize=20, leading=24, alignment=TA_CENTER, spaceAfter=18, textColor=colors.HexColor('#1a1a1a')))
styles.add(ParagraphStyle(name='Section', parent=styles['Heading2'], fontSize=13, leading=16, spaceBefore=12, spaceAfter=6, textColor=colors.HexColor('#0b3d91')))
styles.add(ParagraphStyle(name='Sub', parent=styles['Heading3'], fontSize=11, leading=14, spaceBefore=8, spaceAfter=4))
styles.add(ParagraphStyle(name='BodyJ', parent=styles['Normal'], fontSize=9.5, leading=12, alignment=TA_JUSTIFY, spaceAfter=6))
styles.add(ParagraphStyle(name='Body', parent=styles['Normal'], fontSize=9.5, leading=12, spaceAfter=4))
styles.add(ParagraphStyle(name='Small', parent=styles['Normal'], fontSize=8.5, leading=10, spaceAfter=3))
styles.add(ParagraphStyle(name='Cell', parent=styles['Normal'], fontSize=8, leading=10))
styles.add(ParagraphStyle(name='CellHeader', parent=styles['Normal'], fontSize=8, leading=10, textColor=colors.white, fontName='Helvetica-Bold'))

def cell(txt, header=False):
    if hasattr(txt, 'wrapOn'):
        return txt
    return Paragraph(str(txt), styles['CellHeader'] if header else styles['Cell'])

def make_table(data, colWidths):
    t = Table(data, colWidths=colWidths, repeatRows=1)
    t.setStyle(TableStyle([
        ('BACKGROUND',(0,0),(-1,0),colors.HexColor('#1f4e79')),
        ('TEXTCOLOR',(0,0),(-1,0),colors.white),
        ('FONTNAME',(0,0),(-1,0),'Helvetica-Bold'),
        ('FONTSIZE',(0,0),(-1,-1),8),
        ('VALIGN',(0,0),(-1,-1),'TOP'),
        ('ROWBACKGROUNDS',(0,1),(-1,-1),[colors.white, colors.HexColor('#f2f2f2')]),
        ('GRID',(0,0),(-1,-1),0.5,colors.grey),
        ('PADDING',(0,0),(-1,-1),4),
    ]))
    return t

today = datetime.date.today().strftime('%d/%m/%Y')

# ---------------- Manual ----------------
manual = SimpleDocTemplate('Docs/Manual_Usuario_Project_Null_Sector.pdf', pagesize=letter, rightMargin=36,leftMargin=36, topMargin=36,bottomMargin=36)
story = []
story.append(Paragraph('MANUAL DE USUARIO', styles['DocTitle']))
story.append(Paragraph('<b>Project Null Sector</b><br/>Versión Beta (Criterio SA)<br/>Fecha: ' + today, styles['Body']))
story.append(Spacer(1, 0.1*inch))
story.append(Paragraph('1. Descripción general', styles['Section']))
story.append(Paragraph('Project Null Sector es un videojuego 2D de acción/plataformas en Unity. El jugador controla a un androide en un sector industrial/corporativo, avanza por subniveles, recolecta llaves/fragmentos, combate enemigos y enfrenta un jefe final. La versión beta cumple el alcance SA: duración mínima de 5 minutos (no ciclada), eventos, comportamientos, acciones, colisiones, puntaje y oportunidades/intentos (vidas).', styles['BodyJ']))
story.append(Paragraph('2. Requisitos mínimos', styles['Section']))
req = [['Componente','Requisito mínimo'], [cell('Sistema operativo'),'Windows 10/11 64-bit'], [cell('Procesador'),'Intel i3 / Ryzen 3 o equivalente'], [cell('Memoria RAM'),'4 GB'], [cell('Gráficos'),'GPU con soporte DirectX 11'], [cell('Almacenamiento'),'500 MB libres'], [cell('Entrada'),'Teclado y mouse']]
story.append(make_table([[cell(r[0],True),cell(r[1],True)] for r in req[:1]] + [[cell(r[0]),cell(r[1])] for r in req[1:]], [2.2*inch,4.5*inch]))
story.append(Paragraph('3. Instalación y ejecución', styles['Section']))
story.append(Paragraph('1. Descargar/descomprimir el build del juego. 2. Abrir la carpeta del build. 3. Ejecutar el archivo <b>Project Null Sector.exe</b>. 4. En el menú principal seleccionar <b>Iniciar/Start New Game</b>.', styles['Body']))
story.append(Paragraph('4. Controles', styles['Section']))
controls = [['Acción','Entrada','Descripción'],
 [cell('Mover'),'A/D o Flechas / Stick','Desplazamiento horizontal del jugador.'],
 [cell('Saltar'),'Barra espaciadora / Botón Jump (Input System)','Salto; admite doble salto (máx. 2 saltos).'],
 [cell('Disparar'),'Click izquierdo / Attack (Input System)','Dispara el arma equipada. Con arma burst dispara ráfaga.'],
 [cell('Interactuar/Avanzar'),'Colisión/Trigger','Puertas, pickups, terminales y zonas de transición se activan por proximidad/contacto.'],
 [cell('Pausa/Menú'),'UI/ESC según build','Acceso a opciones del juego cuando esté disponible.']]
story.append(make_table([[cell(c[0],True),cell(c[1],True),cell(c[2],True)] for c in controls[:1]] + [[cell(c[0]),cell(c[1]),cell(c[2])] for c in controls[1:]], [1.6*inch,1.8*inch,3.3*inch]))
story.append(Paragraph('5. Interfaz de usuario (HUD)', styles['Section']))
story.append(Paragraph('• <b>Barra de vida</b>: salud actual del androide.<br/>• <b>Puntaje</b>: puntos acumulados por pickups/eventos.<br/>• <b>Reinicios/vidas</b>: intentos restantes antes de Game Over.<br/>• <b>Arma</b>: arma equipada actual.<br/>• <b>Mensajes de La Voz/Tutorial</b>: retroalimentación de eventos y objetivos.', styles['Body']))
story.append(Paragraph('6. Mecánicas principales', styles['Section']))
mechs = [['Mecánica','Detalle'],
 [cell('Eventos'),'Triggers de zona, oleadas, activación de jefe, colapso de arena y transiciones de escena.'],
 [cell('Comportamientos'),'Enemigos patrullan/persiguen/atacan; jefe ejecuta fases y patrones de ataque.'],
 [cell('Acciones'),'Mover, saltar, disparar, recoger objetos, abrir accesos, cambiar de zona.'],
 [cell('Colisiones'),'Daño por contacto/proyectil, pickups por trigger, plataformas sólidas, zonas de muerte/caída.'],
 [cell('Puntaje'),'Se incrementa al recoger ítems y completar eventos de combate.'],
 [cell('Vidas/Intentos'),'El jugador cuenta con reinicios limitados; al agotarse se muestra Game Over.']]
story.append(make_table([[cell(r[0],True),cell(r[1],True)] for r in mechs[:1]] + [[cell(r[0]),cell(r[1])] for r in mechs[1:]], [1.8*inch,4.9*inch]))
story.append(Paragraph('7. Flujo de juego (Beta SA)', styles['Section']))
story.append(Paragraph('1. <b>02_SubnivelesCorp</b>: exploración, combate y recolección.<br/>2. <b>03_SubnivelesCorp</b>: progresión, llave/puerta secreta, ruta a zona 3.5.<br/>3. <b>03_2_Secret_SubNivel2</b>: ruta secreta, recompensa/arma burst.<br/>4. <b>03_5_HabilidadArena</b>: oleadas de enemigos para preparar al jugador.<br/>5. <b>04_BossArena</b>: pelea de jefe con refuerzos por umbral de vida; al caer/colapsar continúa a 05.<br/>6. <b>05_NuevaZona</b>: continuación del gameplay tras la arena.', styles['Body']))
story.append(Paragraph('8. Reglas y condiciones', styles['Section']))
story.append(Paragraph('• Si la vida llega a 0, se consume un reinicio y reaparece según checkpoint/spawn.<br/>• Si no quedan reinicios, aparece Game Over.<br/>• Algunas puertas requieren llaves/fragmentos (ej. llave secreta, llave boss, 5 fragmentos para acceso).<br/>• Los pickups/llaves recogidos no reaparecen dentro de la misma run.', styles['Body']))
story.append(Paragraph('9. Solución de problemas', styles['Section']))
story.append(Paragraph('• <b>No inicia</b>: verificar DirectX/Visual C++ y ejecutar como administrador.<br/>• <b>Sin audio</b>: revisar volumen de Windows y dispositivo de salida.<br/>• <b>Input no responde</b>: verificar teclado/mouse y que la ventana del juego tenga foco.<br/>• <b>Caída FPS</b>: cerrar apps en segundo plano y reducir resolución.', styles['Body']))
story.append(Paragraph('10. Créditos', styles['Section']))
story.append(Paragraph('Proyecto: Project Null Sector (2026). Equipo: desarrollo y pruebas internas de beta SA. Motor: Unity 2D. Documento generado para entrega SA.', styles['Body']))
manual.build(story)

# ---------------- Test Report ----------------
report = SimpleDocTemplate('Docs/Reporte_Pruebas_Project_Null_Sector.pdf', pagesize=letter, rightMargin=30,leftMargin=30, topMargin=30,bottomMargin=30)

def bug(id, sev, pri, desc, steps, info, expected, freq):
    return [cell(id), cell(sev), cell(pri), cell(desc), cell(steps), cell(info), cell(expected), cell(freq)]

bugs = []
# Crítica
bugs += [
 bug('BUG-CR-01','Crítica','P1','El jugador cae fuera del mapa al regresar de 03 a 02 en ciertos spawns.','1) Ir de 02 a 03. 2) Usar retorno a 02. 3) Observar posición de spawn.','Spawn cercano a borde/zona de caída; reproducido en build beta.','El jugador aparece en spawn seguro y puede continuar.','Frecuente'),
 bug('BUG-CR-02','Crítica','P1','La llave secreta no aparecía en 02 tras merge, bloqueando ruta 03.2.','1) Cargar 02. 2) Buscar KeySecret. 3) Intentar abrir puerta secreta en 03.','Objeto ausente en escena; afecta progresión opcional SA.','La llave secreta debe estar disponible y permitir acceso a 03.2.','Ocasional'),
 bug('BUG-CR-03','Crítica','P1','Pickups reaparecían al cambiar de zona por no persistir estado en run.','1) Recoger pickup en 03. 2) Ir a 02 y volver a 03. 3) Observar pickup.','Faltaba persistencia en GameManager/IDs de pickup.','Pickup recogido no debe reaparecer en la misma run.','Frecuente'),
 bug('BUG-CR-04','Crítica','P1','El jefe podía quedar inaccesible o transición final no continuaba correctamente.','1) Llegar a 04. 2) Derrotar boss. 3) Esperar colapso/transición.','Flujo post-boss dependía de RequestVictory y colapso parcial.','Tras derrota y caída, el gameplay debe continuar en 05.','Ocasional'),
 bug('BUG-CR-05','Crítica','P1','Colisión del player desalineada con sprite provocaba flotación y errores de salto.','1) Cargar 03. 2) Pararse en plataformas Route03. 3) Observar separación visual.','Collider 0.72x1.7 offset -0.15 en algunas escenas.','El collider debe alinearse al sprite; el jugador pisa la plataforma.','Frecuente'),
]
# Alta
bugs += [
 bug('BUG-AL-01','Alta','P1','Door/GoalZone secreta no permite ingreso sin feedback claro al jugador.','1) Ir a puerta secreta en 03 sin llave. 2) Intentar entrar.','Requiere HasSecretKey; mensaje dependía de UI.','Mostrar mensaje claro de llave requerida y permitir entrada con llave.','Frecuente'),
 bug('BUG-AL-02','Alta','P2','Enemigos bloqueaban físicamente al player por colisiones no deseadas.','1) Acercarse a enemigo en 02/03. 2) Intentar pasar por encima/lado.','Faltaba IgnoreCollision selectivo con player en ciertos casos.','Contacto debe causar daño/control, no bloqueo injusto.','Frecuente'),
 bug('BUG-AL-03','Alta','P2','Fragmentos de llave con ID duplicado impedían abrir KeyAccessGate (5/5).','1) Recoger fragmentos en zonas. 2) Llegar a KeyAccessGate_Entrance.','Varias instancias usaban id=4.','Cada fragmento debe tener ID 0-4 y abrir barrera al completar 5/5.','Frecuente'),
 bug('BUG-AL-04','Alta','P2','Al tomar arma en 03.2 se reporta reinicio/comportamiento inesperado.','1) Entrar a 03_2_Secret_SubNivel2. 2) Tomar WeaponPickup_Burst. 3) Observar estado.','Pendiente captura de log de consola; no reproducido en código estático.','Arma se equipa, se marca como recogida y no recarga/reinicia escena.','Intermitente'),
 bug('BUG-AL-05','Alta','P2','Boss demasiado pasivo; poca presión al jugador.','1) Entrar a 04_BossArena. 2) Combatir boss por 1 min. 3) Evaluar ritmo.','Tiempos idle/recover altos y daño bajo.','Boss debe ser agresivo pero justo, con fase 2 y refuerzos.','Frecuente'),
]
# Media
bugs += [
 bug('BUG-ME-01','Media','P2','Plataformas Route03_Upper_* se sentían flotantes por collider desalineado.','1) Saltar sobre Route03_Upper_10 en 03. 2) Observar aterrizaje.','SR size override sin AutoTiling/offset ajustado.','Collider debe coincidir con visual de plataforma.','Frecuente'),
 bug('BUG-ME-02','Media','P3','Fondos/parallax en 03.2 no coincidían con 03 al inicio.','1) Entrar a 03_2_Secret_SubNivel2. 2) Comparar con 03.','Background diferente antes de ajuste.','03.2 debe mantener coherencia visual con 03.','Ocasional'),
 bug('BUG-ME-03','Media','P3','Mensajes de tutorial/voz podían solaparse o no ser claros.','1) Activar múltiples triggers. 2) Observar UI.','Depende de timing de triggers.','Mensajes deben ser legibles, priorizados y no bloquear gameplay.','Intermitente'),
 bug('BUG-ME-04','Media','P3','Enemigos de oleadas 3.5/04 usaban sprites no deseados o escala inconsistente.','1) Ejecutar setup 03_5/04. 2) Observar enemigos.','Setups usaban prefabs base; se ajustaron sprites EA.','Usar sprites de Robot Shooting Game Enemies con escala consistente.','Frecuente'),
 bug('BUG-ME-05','Media','P3','Retorno entre zonas podía confundir spawn si no se preservaba punto.','1) Regresar de 03 a 02 o 04 a 03. 2) Observar posición.','Faltaba targetSpawnPointName en algunos flujos.','Regresar debe colocar al player en spawn seguro y coherente.','Ocasional'),
]
# Baja
bugs += [
 bug('BUG-BA-01','Baja','P3','Warnings CS0618 por APIs obsoletas en editor scripts.','1) Compilar proyecto en Unity. 2) Revisar consola.','FindObjectsByType/FindFirstObjectByType con overloads obsoletos.','Sin warnings de deprecación en scripts propios.','Frecuente'),
 bug('BUG-BA-02','Baja','P4','Broken PPtr por MetroidvaniaLayout ID en escenas 02/03/04.','1) Abrir escena. 2) Revisar consola Unity.','IDs de TransformParent obsoletos tras merge/colega.','Escenas sin referencias rotas.','Ocasional'),
 bug('BUG-BA-03','Baja','P4','Naming inconsistente de objetos generados (BossWave/Route03).','1) Inspeccionar jerarquía en escenas. 2) Comparar nombres.','Generación automática y ajustes manuales.','Nombres claros y consistentes para depuración.','Frecuente'),
 bug('BUG-BA-04','Baja','P4','Algunos pickups no tienen feedback visual/audio uniforme.','1) Recoger distintos pickups. 2) Comparar respuesta.','Depende del prefab/configuración.','Todo pickup debe dar feedback claro de recolección.','Intermitente'),
 bug('BUG-BA-05','Baja','P4','Ajustes de .vscode/settings.json aparecen en working tree local.','1) Ejecutar git status. 2) Ver archivo modificado.','Configuración local de IDE.','No incluir archivos locales/ajenos en commits de gameplay.','Frecuente'),
]

story = []
story.append(Paragraph('REPORTE DE PRUEBAS - BETA SA', styles['DocTitle']))
story.append(Paragraph('<b>Project Null Sector</b><br/>Versión: Beta SA<br/>Fecha: ' + today + '<br/>Entorno: Windows 11, Unity 2D, build/editor play mode', styles['Body']))
story.append(Paragraph('1. Objetivo', styles['Section']))
story.append(Paragraph('Verificar el cumplimiento del criterio SA: duración mínima 5 minutos no ciclada, eventos, comportamientos, acciones, colisiones, puntaje y vidas/intentos; además de estabilidad en flujo 02→03→03.2→03.5→04→05.', styles['BodyJ']))
story.append(Paragraph('2. Alcance de pruebas', styles['Section']))
story.append(Paragraph('Pruebas funcionales de gameplay, regresión de bugs críticos, persistencia de pickups/llaves, transiciones de escena, combate de enemigos/jefe, HUD y colisiones.', styles['Body']))
story.append(Paragraph('3. Resumen ejecutivo', styles['Section']))
summary = [['Severidad','Total','Abiertos','Cerrados/mitigados'],
 [cell('Crítica'),cell('5'),cell('1'),cell('4')],
 [cell('Alta'),cell('5'),cell('1'),cell('4')],
 [cell('Media'),cell('5'),cell('0'),cell('5')],
 [cell('Baja'),cell('5'),cell('0'),cell('5')],
 [cell('Total'),cell('20'),cell('2'),cell('18')]]
story.append(make_table([[cell(r[0],True),cell(r[1],True),cell(r[2],True),cell(r[3],True)] for r in summary[:1]] + [[cell(r[0]),cell(r[1]),cell(r[2]),cell(r[3])] for r in summary[1:]], [2*inch,1*inch,1.3*inch,1.7*inch]))
story.append(Paragraph('<br/><b>Nota:</b> BUG-AL-04 queda abierto por requerir log de consola en reproducción; BUG-CR-04 mitigado en código, pendiente smoke test final en Unity.', styles['Small']))
story.append(Paragraph('4. Matriz de defectos', styles['Section']))
header = [cell('ID',True),cell('Sev',True),cell('Pri',True),cell('Descripción',True),cell('Pasos',True),cell('Info adicional',True),cell('Esperado',True),cell('Frecuencia',True)]
table_data = [header] + bugs
story.append(make_table(table_data, [0.55*inch,0.45*inch,0.3*inch,1.25*inch,1.25*inch,1.1*inch,1.2*inch,0.6*inch]))
story.append(Paragraph('5. Conclusión', styles['Section']))
story.append(Paragraph('La beta SA presenta el flujo principal implementado y la mayoría de defectos críticos/altos mitigados. Se recomienda ejecutar smoke test final en Unity (Play Mode nuevo) para validar transiciones 03.5→04→05, spawns por umbral de boss, y la recolección/persistencia de llaves y pickups.', styles['BodyJ']))
report.build(story)
print('ok')
