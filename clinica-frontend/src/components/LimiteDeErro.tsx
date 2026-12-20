import { Component, type ErrorInfo, type ReactNode } from "react";
import { AlertTriangle } from "lucide-react";
import Button from "./ui/Button";

type Props = {
  children: ReactNode;
  /** Quando muda (ex.: a aba aberta), o erro é esquecido e a tela tenta de novo. */
  chave?: string;
  /** "tela": o resto do portal (menu) continua funcionando. "geral": último recurso, recarrega a página. */
  nivel?: "tela" | "geral";
};

type State = { erro: Error | null; chave?: string };

/**
 * Error boundary (ver docs/adr/0012): um erro de renderização numa tela não deixa o portal inteiro em
 * branco. Mostra um aviso com "Tentar de novo" e registra o erro no console para quem for investigar.
 */
export default class LimiteDeErro extends Component<Props, State> {
  state: State = { erro: null, chave: this.props.chave };

  static getDerivedStateFromError(erro: Error): Partial<State> {
    return { erro };
  }

  static getDerivedStateFromProps(props: Props, state: State): Partial<State> | null {
    // Trocou de aba: esquece o erro da aba anterior.
    return props.chave !== state.chave ? { erro: null, chave: props.chave } : null;
  }

  componentDidCatch(erro: Error, info: ErrorInfo) {
    console.error("Erro ao mostrar a tela:", erro, info.componentStack);
  }

  private tentarDeNovo = () => {
    if (this.props.nivel === "geral") window.location.reload();
    else this.setState({ erro: null });
  };

  render() {
    if (!this.state.erro) return this.props.children;

    const geral = this.props.nivel === "geral";
    return (
      <div role="alert" className={`flex flex-col items-center justify-center text-center gap-3 p-8 ${geral ? "min-h-screen" : "min-h-[320px]"}`}>
        <AlertTriangle size={32} className="text-amber-500" aria-hidden />
        <h2 className="text-lg font-semibold text-ink m-0">
          {geral ? "O portal encontrou um problema." : "Não foi possível mostrar esta tela."}
        </h2>
        <p className="text-[13px] text-body m-0 max-w-md">
          {geral
            ? "Recarregue a página. Se o problema continuar, avise a equipe da clínica."
            : "Tente de novo ou abra outra opção do menu. Se o problema continuar, avise a equipe da clínica."}
        </p>
        <Button onClick={this.tentarDeNovo}>{geral ? "Recarregar" : "Tentar de novo"}</Button>
      </div>
    );
  }
}
