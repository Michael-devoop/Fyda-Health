import { ShieldCheck } from "lucide-react"
import type { ReactNode } from "react"
import { cn } from "../lib/utils"
import { Card, CardDescription, CardTitle } from "./card"

export const loginInputClassName =
  "h-10 rounded-lg border-[#C9E0F2] bg-white focus-visible:border-[#0099FF] focus-visible:ring-[#0099FF]/25"

export const loginCodeInputClassName =
  "h-12 rounded-lg border-[#C9E0F2] bg-white text-center font-mono text-xl tracking-[0.45em] focus-visible:border-[#0099FF] focus-visible:ring-[#0099FF]/25"

export const loginPrimaryButtonClassName =
  "h-10 rounded-lg bg-[#0099FF] font-semibold text-[#052337] shadow-[0_10px_24px_-10px_rgba(0,153,255,0.8)] hover:bg-[#33ADFF] hover:text-[#052337]"

export const loginSecondaryButtonClassName =
  "h-10 rounded-lg border-[#C9E0F2] bg-white text-[#0F2740] hover:bg-[#EEF8FF] hover:text-[#0077CC]"

export const loginNoticeClassName =
  "rounded-xl border border-[#B8DFFF] bg-[#E6F5FF] px-3 py-2 text-sm text-[#0F2740]"

export const loginErrorClassName =
  "rounded-lg border border-[#F1C9BE] bg-[#FCF4F1] px-3 py-2 text-sm text-[#8E3522]"

export const loginHintClassName =
  "rounded-xl border border-[#D9E8F5] bg-[#F7FBFF] p-3 text-xs leading-5 text-[#5E768A]"

interface LoginShellProps {
  footerText: string
  children: ReactNode
  className?: string
}

export function LoginShell({
  footerText,
  children,
  className,
}: LoginShellProps) {
  return (
    <div className="relative flex min-h-screen items-center justify-center overflow-hidden bg-[#FDFDFE] p-4 sm:p-6">
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -top-40 -left-32 size-[28rem] rounded-full bg-[#7DD3FC]/30 blur-3xl"
      />
      <div
        aria-hidden="true"
        className="pointer-events-none absolute -right-32 -bottom-40 size-[28rem] rounded-full bg-[#0099FF]/20 blur-3xl"
      />

      <main className="relative w-full max-w-md">
        <Card
          className={cn(
            "rounded-2xl border-[#D9E8F5] bg-[#FDFDFE]/95 shadow-[0_28px_80px_-32px_rgba(0,153,255,0.45)] backdrop-blur",
            className,
          )}
        >
          {children}
        </Card>

        <p className="mt-5 flex items-center justify-center gap-1.5 text-xs text-[#5E768A]">
          <ShieldCheck
            aria-hidden="true"
            className="size-3.5 text-[#0077CC]"
          />
          {footerText}
        </p>
      </main>
    </div>
  )
}

export function LoginBrand({ alt = "Fyda Health" }: { alt?: string }) {
  return (
    <div className="inline-flex w-fit items-center rounded-xl border border-[#D9E8F5] bg-white px-3 py-2 shadow-sm">
      <img src="/logo.png" alt={alt} className="h-9 w-auto" />
    </div>
  )
}

interface LoginHeadingProps {
  title: ReactNode
  description?: ReactNode
  id?: string
}

export function LoginHeading({ title, description, id }: LoginHeadingProps) {
  return (
    <div className="space-y-1.5">
      <CardTitle id={id} className="text-[#052337]">
        {title}
      </CardTitle>
      {description ? (
        <CardDescription className="text-[#5E768A]">
          {description}
        </CardDescription>
      ) : null}
    </div>
  )
}
