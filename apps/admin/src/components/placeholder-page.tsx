import type { LucideIcon } from 'lucide-react'

export function PlaceholderPage({
  eyebrow,
  title,
  description,
  icon: Icon,
}: {
  eyebrow: string
  title: string
  description: string
  icon: LucideIcon
}) {
  return (
    <section className="mx-auto flex w-full max-w-[1440px] flex-col gap-5">
      <header>
        <p className="text-xs font-semibold tracking-[0.14em] text-[#0077CC] uppercase">
          {eyebrow}
        </p>
        <h1 className="mt-1 text-2xl font-semibold tracking-tight text-[#0F2740] md:text-[28px]">
          {title}
        </h1>
        <p className="mt-1 max-w-2xl text-sm text-[#526F84]">{description}</p>
      </header>
      <div className="grid place-items-center rounded-2xl border border-dashed border-[#C9E0F2] bg-[#FDFDFE]/70 px-6 py-16 text-center">
        <span className="grid size-12 place-items-center rounded-2xl bg-[#E8F4FB] text-[#0077CC]">
          <Icon aria-hidden="true" className="size-5" />
        </span>
        <h2 className="mt-4 text-base font-semibold text-[#1F3A52]">
          This workspace is being prepared
        </h2>
        <p className="mt-1 max-w-md text-sm text-[#526F84]">
          The {title.toLowerCase()} area will appear here once it is connected
          to the national health record platform.
        </p>
      </div>
    </section>
  )
}
