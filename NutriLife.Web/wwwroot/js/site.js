document.getElementById('testar').addEventListener('click', async () => {
 const output = document.getElementById('resultado'); output.textContent = 'Consultando...';
 try { const response = await fetch('/api/diagnostico'); if (!response.ok) throw new Error(); const data = await response.json(); output.textContent = data.aplicacao + ': API funcionando.'; } catch { output.textContent = 'Não foi possível consultar a API.'; }
});
