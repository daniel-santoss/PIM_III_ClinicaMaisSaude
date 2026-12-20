import type { ErrorBoundaryProps } from 'expo-router';
import { useEffect } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';

import { cores } from '@/constants/tema';

// Tela mostrada quando um erro de renderização escapa de uma tela do app (ErrorBoundary do Expo
// Router, exportado no _layout raiz; ver docs/adr/0012). Em vez de fechar o app ou deixar a tela em
// branco, explica o problema e oferece "Tentar de novo".
export default function TelaDeErro({ error, retry }: ErrorBoundaryProps) {
  useEffect(() => {
    console.error('Erro ao mostrar a tela:', error);
  }, [error]);

  return (
    <View style={styles.container} accessibilityRole="alert">
      <Text style={styles.titulo}>Não foi possível mostrar esta tela.</Text>
      <Text style={styles.texto}>
        Tente de novo. Se o problema continuar, feche e abra o app ou fale com a clínica.
      </Text>
      <Pressable style={styles.botao} onPress={retry} accessibilityRole="button">
        <Text style={styles.botaoTexto}>Tentar de novo</Text>
      </Pressable>
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    padding: 24,
    gap: 12,
    backgroundColor: cores.fundo,
  },
  titulo: { fontSize: 18, fontWeight: '600', color: cores.texto, textAlign: 'center' },
  texto: { fontSize: 14, color: cores.textoSecundario, textAlign: 'center', maxWidth: 320 },
  botao: {
    marginTop: 8,
    backgroundColor: cores.primaria,
    paddingHorizontal: 20,
    paddingVertical: 12,
    borderRadius: 8,
  },
  botaoTexto: { color: '#FFFFFF', fontWeight: '600', fontSize: 15 },
});
